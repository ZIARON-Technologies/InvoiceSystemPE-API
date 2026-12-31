using InvoiceSystemPE.Application.Customers;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Domain.Validation;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Emisión y consulta de comprobantes electrónicos de la empresa activa.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class DocumentService(
    IDocumentRepository documentRepository,
    IDocumentSeriesRepository documentSeriesRepository,
    ICompanyRepository companyRepository,
    ICustomerRepository customerRepository,
    IProductRepository productRepository,
    ISunatCatalogRepository catalogs,
    ISunatProductRepository sunatProducts,
    ISunatCredentials credentials,
    IXmlGenerator generator,
    IDocumentPdfGenerator pdfGenerator,
    IFileStorage storage,
    IDocumentSubmitter submission,
    ISubscriptionService subscriptions,
    IAuditLog audit,
    IssuanceOptions options,
    TimeProvider clock,
    ILogger<DocumentService> logger) : IDocumentService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    public async Task<ApiResponse<DocumentDetail>> IssuePublicAsync(int companyId, IssuanceData data, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(data?.IdempotencyKey))
        {
            return ApiResponse<DocumentDetail>.Invalid("idempotencyKey", AppResponseMessages.PublicApi.DocumentIdempotencyRequired, AppResponseCodes.Messages.PublicApi.DocumentIdempotencyRequired);
        }

        return await IssueAsync(companyId, data, cancellationToken);
    }

    /// <summary>
    /// Campo de los errores sobre las facturas de anticipo.
    /// </summary>
    private const string PrepaymentField = "prepayments";

    /// <summary>
    /// Campo del comprobante que modifica una nota.
    /// </summary>
    private const string ModifiedDocumentField = "note.publicIdModifiedDocument";

    /// <summary>
    /// Mensaje cuando se repite una clave de idempotencia con otros datos.
    /// </summary>
    private const string DifferentIdempotency = AppResponseMessages.DocumentMessages.Message001;

    /// <summary>
    /// Define el valor constante MaxSize.
    /// </summary>
    private const int MaxSize = 100;

    /// <summary>
    /// Define el valor constante NotFound.
    /// </summary>
    private const string NotFound = AppResponseMessages.SharedErrors.DocumentNotFound;

    /// <summary>
    /// Nombre que usa la boleta cuando el cliente no se identifica (montos bajos).
    /// </summary>
    public const string SeveralCustomer = "CLIENTES VARIOS";

    /// <summary>
    /// Almacena el estado asociado a Json.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Emite una factura, boleta o nota: calcula los totales, valida contra las reglas de SUNAT, toma el siguiente número
    /// de la serie (sin saltos ni duplicados), genera y firma el XML y, si se pide, lo envía a SUNAT en el momento.
    /// Si SUNAT no responde, el comprobante queda emitido y el Worker lo reenvía.
    /// </summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="data">Datos de la venta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El comprobante con su estado en SUNAT, o los errores de validación por campo.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<DocumentDetail>> IssueAsync(int companyId, IssuanceData data, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(data);
        // Idempotencia: el mismo pedido repetido devuelve el comprobante que ya se creó.
        var idempotencyKey = TextHelper.Clean(data.IdempotencyKey);
        var fingerprint = idempotencyKey is null ? null : RequestFingerprint.Calculate(data);
        if (idempotencyKey is { Length: > 80 })
        {
            return ApiResponse<DocumentDetail>.Invalid("idempotencyKey", AppResponseMessages.BusinessErrors.Validation009, AppResponseCodes.Messages.BusinessErrors.Validation009);
        }

        var repeated = await SearchRepeatedAsync(idempotencyKey, fingerprint, cancellationToken);
        if (repeated is not null)
        {
            return repeated;
        }

        var allowed = await subscriptions.CanIssueAsync(companyId, cancellationToken);
        if (!allowed.Status)
        {
            return ApiResponse<DocumentDetail>.Forbidden(allowed.Message, allowed.MessageCode);
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<DocumentDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        // 1. Datos de entrada: tipo, serie, cliente e ítems.
        var errors = new ValidationErrors();
        var (series, document, lines) = await PrepareAsync(company, data, idempotencyKey, errors, cancellationToken);
        if (errors.Count > 0 || series is null || document is null)
        {
            return ApiResponse<DocumentDetail>.Invalid(errors);
        }

        document.IdempotencyFingerprint = fingerprint;

        // 2. Cálculo de totales (como lo valida SUNAT).
        try
        {
            CalculatedDocument.Apply(document, lines, new CalculationParameters(
                options.IgvPercentage, options.IcbperPerBag, data.PercentageGlobalDiscount));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return ApiResponse<DocumentDetail>.Invalid("items", ex.Message, AppResponseCodes.Messages.ValidationDetails.CalculationFailure);
        }

        // Operaciones tributarias de la factura: anticipos, detracción, percepción y retención del IGV.
        ApplyTaxOperations(document, data, company);
        var noteError = ValidateNoteAmounts(document);
        if (noteError is not null)
        {
            return ApiResponse<DocumentDetail>.Invalid("items", noteError, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceeds);
        }

        var balanceError = await ValidateCreditNoteBalanceAsync(document, cancellationToken);
        if (balanceError is not null)
        {
            return ApiResponse<DocumentDetail>.Invalid("items", balanceError, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceedsBalance);
        }

        AddInstallments(document, data);

        // 3. Reglas de SUNAT (se valida con el número que tomaría; el definitivo se asigna al guardar).
        document.Number = series.LastNumber + 1;
        var problems = await ValidateSunatRulesAsync(document, company, cancellationToken);
        if (problems.Count > 0)
        {
            var sunatErrors = problems.ToDictionary(problem => problem.Field, problem => problem.Message);
            var codes = problems.Where(problem => problem.MessageCode is not null)
                .ToDictionary(problem => problem.Field, problem => new[] { problem.MessageCode });
            return ApiResponse<DocumentDetail>.Invalid(sunatErrors, messageCodes: codes.Count == 0 ? null : codes);
        }

        // 4. Certificado: sin él no se puede firmar, y no se gasta un número.
        using var access = await credentials.GetAsync(company, cancellationToken);
        if (access is null)
        {
            return ApiResponse<DocumentDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict011, AppResponseCodes.Messages.BusinessErrors.Conflict011);
        }

        // 5. Número, XML firmado y guardado en una sola transacción: si algo falla, el número no se pierde.
        SignedDocument signedDocument;
        await using (var transaction = await documentRepository.StartTransactionAsync(cancellationToken))
        {
            await documentRepository.BlockAccountAsync(company.AccountId, cancellationToken);
            var existing = await SearchRepeatedAsync(idempotencyKey, fingerprint, cancellationToken);
            if (existing is not null)
            {
                return existing;
            }

            var sourceError = await RevalidateNoteSourceAsync(document, cancellationToken);
            if (sourceError is not null)
            {
                return sourceError;
            }

            allowed = await subscriptions.CanIssueAsync(companyId, cancellationToken);
            if (!allowed.Status)
            {
                return ApiResponse<DocumentDetail>.Forbidden(allowed.Message, allowed.MessageCode);
            }

            document.Number = await documentSeriesRepository.TakeNumberNextAsync(series.Id, cancellationToken);
            signedDocument = generator.GenerateSigned(document, company, access.Certificate);
            document.HashCode = signedDocument.Hash;
            document.XmlPath = DocumentFiles.XmlPath(document, company.Ruc);
            document.Status = DocumentStatus.SubmissionPending;
            var newProducts = await LinkProductsAsync(document, companyId, cancellationToken);
            documentRepository.Add(document);
            await documentRepository.SaveChangesAsync(cancellationToken);
            foreach (var newItem in newProducts)
            {
                await audit.RegisterOperationAsync(AuditActions.CreatedProduct, companyId, nameof(Product), newItem.PublicId.ToString(),
                    new { newItem.Code, newItem.Description, Source = "Emisión", document.Series, document.Number }, cancellationToken);
            }

            // La auditoría va en la misma transacción: si la emisión se deshace, el registro también.
            await audit.RegisterOperationAsync(AuditActions.IssuedDocument, companyId, nameof(Document), document.PublicId.ToString(),
                new { document.DocumentType, document.Series, document.Number, document.Currency, document.Total }, cancellationToken);
            await transaction.ConfirmAsync(cancellationToken);
        }

        // 6. El archivo se guarda después de confirmar (si falla, el envío lo vuelve a generar idéntico).
        await SaveXmlAsync(document, signedDocument, cancellationToken);

        // 7. Envío inmediato (si SUNAT no responde, queda para el Worker).
        if (data.SendNow ?? true)
        {
            await submission.SendAsync(document.PublicId, cancellationToken: cancellationToken);
        }

        return ApiResponse<DocumentDetail>.Ok(Detail(document), AppResponseMessages.DocumentOperations.DocumentProcessed, AppResponseCodes.Messages.DocumentOperations.DocumentProcessed);
    }

    /// <summary>
    /// Si la clave de idempotencia ya se usó, devuelve el comprobante creado con ella (o un conflicto si los datos
    /// no son los mismos). Null si es un pedido nuevo.
    /// </summary>
    /// <param name="idempotencyKey">Clave de idempotencia (opcional).</param>
    /// <param name="fingerprint">Huella de los datos de este pedido.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado del pedido anterior, o null.</returns>
    private async Task<ApiResponse<DocumentDetail>> SearchRepeatedAsync(string idempotencyKey, string fingerprint, CancellationToken cancellationToken)
    {
        if (idempotencyKey is null)
        {
            return null;
        }

        var repeated = await documentRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (repeated is null)
        {
            return null;
        }

        if (repeated.IdempotencyFingerprint != fingerprint)
        {
            return ApiResponse<DocumentDetail>.Conflict(DifferentIdempotency, AppResponseCodes.Messages.DocumentMessages.Message001);
        }

        return ApiResponse<DocumentDetail>.Ok(Detail(repeated), AppResponseMessages.DocumentOperations.DocumentProcessed, AppResponseCodes.Messages.DocumentOperations.DocumentProcessed);
    }

    /// <summary>
    /// Anticipos de cualquier comprobante y, solo en la factura, detracción, percepción y retención del IGV.
    /// </summary>
    /// <param name="document">Comprobante ya calculado.</param>
    /// <param name="data">Datos de emisión.</param>
    /// <param name="company">Empresa emisora (cuenta de detracciones por defecto).</param>
    private static void ApplyTaxOperations(Document document, IssuanceData data, Company company)
    {
        TaxOperations.ApplyPrepayments(document);
        if (document.DocumentType != DocumentType.Invoice)
        {
            return;
        }

        if (data.Detraction is { } detraction)
        {
            TaxOperations.ApplyDetraction(document, TextHelper.Clean(detraction.Code), detraction.Percentage,
                TextHelper.Clean(detraction.Account) ?? company.DetractionAccount, TextHelper.Clean(detraction.PaymentMethod) ?? "001");
        }

        if (data.Perception is { } perception)
        {
            TaxOperations.ApplyPerception(document, TextHelper.Clean(perception.Code));
        }

        if (data.IgvWithholding)
        {
            TaxOperations.ApplyWithholding(document);
        }
    }

    /// <summary>
    /// Reglas de SUNAT y catálogos: un error por campo (el primero de cada uno). Vacío si no hay errores.
    /// </summary>
    /// <param name="document">Comprobante listo para emitir.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Errores por campo.</returns>
    private async Task<IReadOnlyList<ValidationError>> ValidateSunatRulesAsync(Document document, Company company, CancellationToken cancellationToken)
    {
        var rules = new ValidationRules(options.ReceiptAmountRequiresCustomer);
        var problems = DocumentValidator.Validate(document, company, rules).ToList();
        problems.AddRange(await DocumentValidator.ValidateCatalogsAsync(document, catalogs, sunatProducts, cancellationToken));

        return [.. problems
            .GroupBy(p => p.Field)
            .Select(group => group.First())];
    }

    /// <summary>
    /// Guarda el XML firmado. Si falla, solo se registra: el envío lo vuelve a generar idéntico.
    /// </summary>
    /// <param name="document">Comprobante con su ruta de XML.</param>
    /// <param name="signed">Documento firmado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que representa la operación asíncrona.</returns>
    private async Task SaveXmlAsync(Document document, SignedDocument signed, CancellationToken cancellationToken)
    {
        try
        {
            await storage.SaveAsync(document.XmlPath, signed.Xml, cancellationToken);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message010, signed.FileName);
        }
    }

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filter">Valor de entrada 'filter'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Page<DocumentSummary>>> SearchAsync(ListFilter filter, int page, int size, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, MaxSize);
        var (items, total) = await documentRepository.SearchAsync(
            new DocumentFilter(TextHelper.Clean(filter.DocumentType), filter.Status, filter.From, filter.Until, TextHelper.Clean(filter.Search), filter.State),
            page, size, cancellationToken);

        var states = await documentRepository.GetStatusAsync([.. items.Select(c => c.Id)], cancellationToken);
        var summaries = items.Select(c => Summary(c) with { State = State(c, states.GetValueOrDefault(c.Id)) }).ToList();

        return ApiResponse<Page<DocumentSummary>>.Ok(new Page<DocumentSummary>(summaries, total, page, size), AppResponseMessages.DocumentOperations.DocumentsListed, AppResponseCodes.Messages.DocumentOperations.DocumentsListed);
    }

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DocumentDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DocumentDetail>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var states = await documentRepository.GetStatusAsync([document.Id], cancellationToken);
        var data = states.GetValueOrDefault(document.Id);
        var detail = Detail(document) with
        {
            State = State(document, data),
            Actions = DocumentOperationRules.Evaluate(document, data, PeruTime.Today(clock))
        };

        return ApiResponse<DocumentDetail>.Ok(detail, AppResponseMessages.DocumentOperations.DocumentRetrieved, AppResponseCodes.Messages.DocumentOperations.DocumentRetrieved);
    }

    /// <summary>
    /// Notas de crédito y débito emitidas para el comprobante indicado.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<NoteSummary>>> ListNotesAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<IReadOnlyList<NoteSummary>>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var notes = await documentRepository.ListNotesAsync(document.Id, cancellationToken);

        return ApiResponse<IReadOnlyList<NoteSummary>>.Ok([.. notes.Select(n => new NoteSummary(
            n.PublicId, n.DocumentType, DocumentFiles.SeriesNumber(n.Series, n.Number), n.IssueDate,
            n.ReasonCode ?? string.Empty, n.DescriptionReason ?? string.Empty, n.Total, n.Status))], AppResponseMessages.DocumentOperations.NotesListed, AppResponseCodes.Messages.DocumentOperations.NotesListed);
    }

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante que quedó con error de envío (por ejemplo, tras corregir el usuario SOL).
    /// Un comprobante aceptado o rechazado no se reenvía: SUNAT ya lo registró.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DocumentDetail>> ResendAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DocumentDetail>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        if (document.Status is not (DocumentStatus.SubmissionPending or DocumentStatus.SubmissionError))
        {
            var (message, code) = document.Status switch
            {
                DocumentStatus.Sent => (AppResponseMessages.DocumentMessages.Message002, AppResponseCodes.Messages.DocumentMessages.Message002),
                DocumentStatus.Rejected => (AppResponseMessages.DocumentMessages.Message003, AppResponseCodes.Messages.DocumentMessages.Message003),
                _ => (AppResponseMessages.DocumentMessages.Message004, AppResponseCodes.Messages.DocumentMessages.Message004)
            };

            return ApiResponse<DocumentDetail>.Conflict(message, code);
        }

        await submission.SendAsync(publicId, manual: true, cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.ResentDocument, document.CompanyId, nameof(Document), document.PublicId.ToString(),
            new { document.DocumentType, document.Series, document.Number }, cancellationToken);

        return ApiResponse<DocumentDetail>.Ok(Detail(document), AppResponseMessages.DocumentOperations.ResendProcessed, AppResponseCodes.Messages.DocumentOperations.ResendProcessed);
    }

    /// <summary>
    /// XML firmado tal como se envió a SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<DownloadFile>> DownloadXmlAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return DownloadAsync(publicId, c => c.XmlPath, "application/xml", AppResponseMessages.Availability.DocumentXmlUnavailable, AppResponseCodes.Messages.Availability.DocumentXmlUnavailable, cancellationToken);
    }

    /// <summary>
    /// Constancia de recepción (CDR) de SUNAT, en el ZIP que devolvió.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<DownloadFile>> DownloadCdrAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return DownloadAsync(publicId, c => c.CdrPath, "application/zip", AppResponseMessages.Availability.DocumentCdrUnavailable, AppResponseCodes.Messages.Availability.DocumentCdrUnavailable, cancellationToken);
    }

    /// <summary>
    /// Representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="format">Valor de entrada 'format'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DownloadFile>> GeneratePdfAsync(Guid publicId, DocumentPdfFormat format, CancellationToken cancellationToken = default)
    {
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DownloadFile>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var company = await companyRepository.GetAsync(document.CompanyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        var content = pdfGenerator.Generate(document, company, format, await Companies.LogoCompanyService.ReadAsync(storage, company, cancellationToken));
        await audit.RegisterOperationAsync(AuditActions.DownloadedDocument, document.CompanyId, nameof(Document), document.PublicId.ToString(),
            new { document.DocumentType, document.Series, document.Number, File = $"PDF {format}" }, cancellationToken);
        var name = $"{company.Ruc}-{document.DocumentType}-{document.Series}-{document.Number:00000000}-{format.ToString().ToLowerInvariant()}.pdf";

        return ApiResponse<DownloadFile>.Ok(new DownloadFile(name, "application/pdf", content));
    }

    /// <summary>
    /// Valida los datos de entrada y arma el comprobante sin calcular. Deja los errores por campo en <paramref name="errors"/>.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="idempotencyKey">Clave de idempotencia (opcional).</param>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    private async Task<(DocumentSeries Series, Document Document, List<SaleLine> Lines)> PrepareAsync(Company company, IssuanceData data, string idempotencyKey, ValidationErrors errors, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        var type = (data.DocumentType ?? string.Empty).Trim();
        if (type is not (DocumentType.Invoice or DocumentType.Receipt or DocumentType.CreditNote or DocumentType.DebitNote))
        {
            errors.SetError("documentType", AppResponseMessages.BusinessErrors.Validation010, AppResponseCodes.Messages.BusinessErrors.Validation010);
        }

        var modifiedDocument = DocumentType.IsNote(type)
            ? await ResolveNoteAsync(data.Note, errors, cancellationToken)
            : null;
        var series = await ResolveSeriesAsync(type, data.Series, errors, cancellationToken);
        var currency = ReadCurrency(data.Currency, modifiedDocument, errors);
        var issueDate = IssueDate(data.IssueDate, errors);

        var paymentTerms = data.PaymentTerms ?? PaymentTerms.Cash;
        if (!Enum.IsDefined(paymentTerms))
        {
            errors.SetError("paymentTerms", AppResponseMessages.BusinessErrors.Validation011, AppResponseCodes.Messages.BusinessErrors.Validation011);
        }

        var observations = TextHelper.Clean(data.Observations);
        if (observations is { Length: > 500 })
        {
            errors.SetError("observations", AppResponseMessages.BusinessErrors.Validation012, AppResponseCodes.Messages.BusinessErrors.Validation012);
        }

        if (data.PercentageGlobalDiscount is < 0 or > 100)
        {
            errors.SetError("percentageGlobalDiscount", AppResponseMessages.BusinessErrors.Validation013, AppResponseCodes.Messages.BusinessErrors.Validation013);
        }

        var operationType = modifiedDocument?.OperationType ?? TextHelper.Clean(data.OperationType) ?? OperationType.InternalSale;
        var exchangeRate = ReadExchangeRate(data.ExchangeRate, currency, errors);

        var prepayments = await ResolvePrepaymentsAsync(type, data, currency, errors, cancellationToken);
        var lines = ValidateItems(data.Items, errors);
        var customer = modifiedDocument is null
            ? await ResolveCustomerAsync(company.Id, type, data.Customer, errors, cancellationToken)
            : new ResolvedCustomer(modifiedDocument.CustomerId, null, modifiedDocument.CustomerDocumentType,
                modifiedDocument.CustomerDocumentNumber, modifiedDocument.CustomerName,
                modifiedDocument.CustomerAddress, modifiedDocument.CustomerEmail);

        if (errors.Count > 0 || series is null || customer is null)
        {
            return (series, null, lines);
        }

        var document = new Document
        {
            CompanyId = company.Id,
            DocumentType = type,
            Series = series.Code,
            IssueDate = issueDate,
            DueDate = type == DocumentType.Invoice ? data.DueDate : null,
            Currency = currency,
            OperationType = operationType,
            ExchangeRate = exchangeRate,
            IsPrepayment = type == DocumentType.Invoice && data.IsPrepayment,
            CustomerId = customer.CustomerId,
            Customer = customer.New,
            CustomerDocumentType = customer.DocumentType,
            CustomerDocumentNumber = customer.DocumentNumber,
            CustomerName = customer.Name,
            CustomerAddress = customer.Address,
            CustomerEmail = customer.Email,
            PaymentTerms = type == DocumentType.Invoice ? paymentTerms : PaymentTerms.Cash,
            Observations = observations,
            Source = DocumentSource.Panel,
            IdempotencyKey = idempotencyKey,
            Status = DocumentStatus.Draft
        };

        // El cliente de la factura final debe ser el mismo de los anticipos.
        if (prepayments.Any(a => a.Prepayment.CustomerDocumentNumber != document.CustomerDocumentNumber))
        {
            errors.SetError(PrepaymentField, AppResponseMessages.BusinessErrors.Validation014, AppResponseCodes.Messages.BusinessErrors.Validation014);
            return (series, null, lines);
        }

        foreach (var prepayment in prepayments)
        {
            prepayment.CompanyId = company.Id;
            document.Prepayments.Add(prepayment);
        }

        if (modifiedDocument is not null)
        {
            LinkModifiedDocument(document, modifiedDocument, data.Note);
        }

        return (series, document, lines);
    }

    /// <summary>
    /// Datos de una nota: el comprobante que modifica (factura o boleta aceptada), el motivo y el sustento.
    /// </summary>
    /// <param name="note">Datos de la nota.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El comprobante que modifica, o null si no es válido.</returns>
    private async Task<Document> ResolveNoteAsync(NoteData note, ValidationErrors errors, CancellationToken cancellationToken)
    {
        if (TextHelper.Clean(note?.ReasonCode) is null)
        {
            errors.SetError("note.reasonCode", AppResponseMessages.BusinessErrors.Validation015, AppResponseCodes.Messages.BusinessErrors.Validation015);
        }

        var support = TextHelper.Clean(note?.Support);
        if (support is null || support.Length > 500 || support.Any(char.IsControl))
        {
            errors.SetError("note.support", AppResponseMessages.BusinessErrors.Validation016, AppResponseCodes.Messages.BusinessErrors.Validation016);
        }

        if (note?.PublicIdModifiedDocument is not { } idModifiedDocument)
        {
            errors.SetError(ModifiedDocumentField, AppResponseMessages.BusinessErrors.Validation017, AppResponseCodes.Messages.BusinessErrors.Validation017);
            return null;
        }

        var modifiedDocument = await documentRepository.GetAsync(idModifiedDocument, cancellationToken);
        if (modifiedDocument is null || modifiedDocument.DocumentType is not (DocumentType.Invoice or DocumentType.Receipt))
        {
            errors.SetError(ModifiedDocumentField, AppResponseMessages.BusinessErrors.Validation018, AppResponseCodes.Messages.BusinessErrors.Validation018);
            return modifiedDocument;
        }

        if (modifiedDocument.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            errors.SetError(ModifiedDocumentField, AppResponseMessages.BusinessErrors.Validation019, AppResponseCodes.Messages.BusinessErrors.Validation019);
            return modifiedDocument;
        }

        // Ya anulado con una nota de crédito total, o con su baja en proceso: no admite más notas.
        var state = (await documentRepository.GetStatusAsync([modifiedDocument.Id], cancellationToken)).GetValueOrDefault(modifiedDocument.Id);
        if (state?.VoidedWithNote is not null)
        {
            errors.SetError(ModifiedDocumentField, AppResponseMessages.BusinessErrors.Conflict182, AppResponseCodes.Messages.BusinessErrors.Conflict182);
        }
        else if (state?.VoidingStatus is BatchSubmissionStatus.Generated or BatchSubmissionStatus.Sent or BatchSubmissionStatus.SubmissionError)
        {
            errors.SetError(ModifiedDocumentField, AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        return modifiedDocument;
    }

    /// <summary>
    /// La serie elegida, que debe existir para ese tipo de comprobante y estar activa.
    /// </summary>
    /// <param name="type">Tipo de comprobante.</param>
    /// <param name="code">Código de la serie escrito por el usuario.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La serie, o null si no es válida.</returns>
    private async Task<DocumentSeries> ResolveSeriesAsync(string type, string code, ValidationErrors errors, CancellationToken cancellationToken)
    {
        var codeSeries = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (codeSeries.Length == 0)
        {
            errors.SetError("series", AppResponseMessages.BusinessErrors.Validation020, AppResponseCodes.Messages.BusinessErrors.Validation020);
            return null;
        }

        if (errors.ContainsKey("documentType"))
        {
            return null;
        }

        var series = await documentSeriesRepository.GetAsync(type, codeSeries, cancellationToken);
        if (series is null)
        {
            errors.SetError("series", AppResponseMessages.Dynamic.SeriesNotConfigured(codeSeries), AppResponseCodes.Messages.Dynamic.SeriesNotConfigured);
        }
        else if (!series.Active)
        {
            errors.SetError("series", AppResponseMessages.Dynamic.SeriesInactive(codeSeries), AppResponseCodes.Messages.Dynamic.SeriesInactive);
        }

        return series;
    }

    /// <summary>
    /// Moneda del comprobante: la del documento que modifica una nota, la indicada o soles.
    /// </summary>
    /// <param name="requested">Moneda indicada (opcional).</param>
    /// <param name="modifiedDocument">Comprobante que modifica la nota (opcional).</param>
    /// <param name="errors">Errores por campo.</param>
    /// <returns>El código de la moneda.</returns>
    private static string ReadCurrency(string requested, Document modifiedDocument, ValidationErrors errors)
    {
        var currency = modifiedDocument?.Currency;
        currency ??= string.IsNullOrWhiteSpace(requested) ? Currency.Soles : requested.Trim().ToUpperInvariant();

        if (!Currency.Supported.ContainsKey(currency))
        {
            errors.SetError("currency", AppResponseMessages.Dynamic.ChooseCurrency(string.Join(", ", Currency.Supported.Keys)), AppResponseCodes.Messages.Dynamic.ChooseCurrency);
        }

        return currency;
    }

    /// <summary>
    /// Tipo de cambio, solo para monedas distintas de soles: mayor a cero y con hasta 3 decimales.
    /// </summary>
    /// <param name="order">Tipo de cambio indicado (opcional).</param>
    /// <param name="currency">Moneda del comprobante.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <returns>El tipo de cambio, o null.</returns>
    private static decimal? ReadExchangeRate(decimal? order, string currency, ValidationErrors errors)
    {
        if (order is not { } change || currency == Currency.Soles)
        {
            return null;
        }

        if (change is <= 0 or > 99.999m || decimal.Round(change, 3) != change)
        {
            errors.SetError("exchangeRate", AppResponseMessages.BusinessErrors.Validation021, AppResponseCodes.Messages.BusinessErrors.Validation021);
            return null;
        }

        return change;
    }

    /// <summary>
    /// Copia en la nota los datos del comprobante que modifica, el motivo y el sustento.
    /// </summary>
    /// <param name="document">Nota que se emite.</param>
    /// <param name="modifiedDocument">Comprobante que modifica.</param>
    /// <param name="note">Datos de la nota.</param>
    private static void LinkModifiedDocument(Document document, Document modifiedDocument, NoteData note)
    {
        document.ModifiedDocumentId = modifiedDocument.Id;
        document.ModifiedDocument = modifiedDocument;
        document.ModifiedDocumentType = modifiedDocument.DocumentType;
        document.ModifiedDocumentSeries = modifiedDocument.Series;
        document.ModifiedDocumentNumber = modifiedDocument.Number;
        document.ReasonCode = TextHelper.Clean(note.ReasonCode);
        document.DescriptionReason = TextHelper.Clean(note.Support);
    }

    /// <summary>
    /// Convierte los ítems de entrada en líneas de venta, con los errores de forma de cada uno.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <returns>El resultado de la operación.</returns>
    private List<SaleLine> ValidateItems(IReadOnlyList<DocumentItemData> items, ValidationErrors errors)
    {
        var lines = new List<SaleLine>();
        if (items is null || items.Count == 0)
        {
            errors.SetError("items", AppResponseMessages.BusinessErrors.Validation022, AppResponseCodes.Messages.BusinessErrors.Validation022);
            return lines;
        }

        if (items.Count > options.MaxItems)
        {
            errors.SetError("items", AppResponseMessages.Dynamic.MaximumItems(options.MaxItems), AppResponseCodes.Messages.Dynamic.MaximumItems);
            return lines;
        }

        for (var i = 0; i < items.Count; i++)
        {
            lines.Add(ValidateItem(items[i], $"items[{i}]", errors));
        }

        return lines;
    }

    /// <summary>
    /// Un ítem: descripción, cantidad y precio mayores a cero y descuento entre 0 y 100%.
    /// </summary>
    /// <param name="item">Ítem de entrada.</param>
    /// <param name="field">Prefijo del campo para los errores (por ejemplo, <c>items[0]</c>).</param>
    /// <param name="errors">Errores por campo.</param>
    /// <returns>La línea de venta.</returns>
    private static SaleLine ValidateItem(DocumentItemData item, string field, ValidationErrors errors)
    {
        var description = TextHelper.Clean(item.Description);
        if (description is null)
        {
            errors.SetError($"{field}.description", AppResponseMessages.BusinessErrors.Validation023, AppResponseCodes.Messages.BusinessErrors.Validation023);
        }

        if (item.Quantity <= 0)
        {
            errors.SetError($"{field}.quantity", AppResponseMessages.BusinessErrors.Validation024, AppResponseCodes.Messages.BusinessErrors.Validation024);
        }

        if (item.UnitPrice <= 0)
        {
            errors.SetError($"{field}.unitPrice", AppResponseMessages.BusinessErrors.Validation025, AppResponseCodes.Messages.BusinessErrors.Validation025);
        }

        if (item.PercentageDiscount is < 0 or > 100)
        {
            errors.SetError($"{field}.percentageDiscount", AppResponseMessages.BusinessErrors.Validation013, AppResponseCodes.Messages.BusinessErrors.Validation013);
        }

        // El descuento por monto (con IGV) deja algo por cobrar y no se combina con el porcentaje.
        if (item.AmountDiscount < 0 || (item.AmountDiscount > 0 && (item.PercentageDiscount != 0
            || item.AmountDiscount >= Math.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero))))
        {
            errors.SetError($"{field}.amountDiscount", AppResponseMessages.BusinessErrors.Validation140, AppResponseCodes.Messages.BusinessErrors.Validation140);
        }

        var unit = string.IsNullOrWhiteSpace(item.UnitOfMeasure) ? UnitOfMeasure.Unit : item.UnitOfMeasure.Trim().ToUpperInvariant();
        var affectation = string.IsNullOrWhiteSpace(item.IgvAffectationType) ? IgvAffectationType.Taxable : item.IgvAffectationType.Trim();

        return new SaleLine(
            new SaleItem(item.Quantity, item.UnitPrice, affectation, item.PercentageDiscount, item.IcbperTaxable, item.AmountDiscount),
            description ?? string.Empty,
            unit,
            TextHelper.Clean(item.Code),
            TextHelper.Clean(item.SunatProductCode));
    }

    /// <summary>
    /// Datos del cliente que se copian al comprobante.
    /// </summary>
    /// <param name="CustomerId">Cliente registrado que ya existía.</param>
    /// <param name="New">Cliente nuevo que se guarda junto con el comprobante (escrito por primera vez).</param>
    /// <param name="DocumentType">Catálogo 06.</param>
    /// <param name="DocumentNumber">Número limpio ("-" sin documento).</param>
    /// <param name="Name">Nombre o razón social que va en el comprobante.</param>
    /// <param name="Address">Dirección (opcional).</param>
    /// <param name="Email">Correo (opcional).</param>
    private sealed record ResolvedCustomer(int? CustomerId, Customer New, string DocumentType, string DocumentNumber, string Name, string Address, string Email);

    /// <summary>
    /// El cliente registrado, el escrito al emitir o, en una boleta sin cliente, "Clientes varios" (tipo 0, número "-").
    /// Un cliente escrito a mano queda registrado en la empresa (o se enlaza al que ya tenía ese documento), para que la
    /// próxima vez se complete solo al escribir su número.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ResolvedCustomer> ResolveCustomerAsync(int companyId, string documentType, DocumentCustomerData data, ValidationErrors errors, CancellationToken cancellationToken)
    {
        if (data?.PublicId is { } idCustomer)
        {
            var registered = await customerRepository.GetAsync(idCustomer, cancellationToken);
            if (registered is null || !registered.Active)
            {
                errors.SetError("customer", AppResponseMessages.BusinessErrors.Validation026, AppResponseCodes.Messages.BusinessErrors.Validation026);
                return null;
            }

            return new ResolvedCustomer(registered.Id, null, registered.IdentityDocumentType, registered.DocumentNumber, registered.Name, registered.Address, registered.Email);
        }

        var type = TextHelper.Clean(data?.DocumentType);
        if (type is null || type == IdentityDocumentType.WithoutDocument)
        {
            if (documentType == DocumentType.Invoice)
            {
                errors.SetError("customer.documentType", AppResponseMessages.BusinessErrors.Validation027, AppResponseCodes.Messages.BusinessErrors.Validation027);
                return null;
            }

            // Boleta sin cliente identificado; el validador exige identificarlo si supera el monto de la norma.
            return new ResolvedCustomer(null, null, IdentityDocumentType.WithoutDocument, "-", TextHelper.Clean(data?.Name) ?? SeveralCustomer, null, null);
        }

        if (!CustomerRules.DocumentTypes.ContainsKey(type))
        {
            errors.SetError("customer.documentType", AppResponseMessages.BusinessErrors.Validation028, AppResponseCodes.Messages.BusinessErrors.Validation028);
            return null;
        }

        var written = ValidateWrittenCustomer(type, data, errors);
        if (written is null)
        {
            return null;
        }

        var (number, name, address) = written.Value;
        var email = TextHelper.Clean(data.Email)?.ToLowerInvariant();
        var existing = await customerRepository.GetByDocumentAsync(type, number, cancellationToken);
        if (existing is not null)
        {
            // Ya lo teníamos: se completa la dirección si antes no la tenía. El comprobante lleva lo escrito ahora.
            if (existing.Address is null && address is not null)
            {
                existing.Address = address;
            }

            return new ResolvedCustomer(existing.Id, null, type, number, name, address, email);
        }

        var newItem = new Customer
        {
            CompanyId = companyId,
            IdentityDocumentType = type,
            DocumentNumber = number,
            Name = name,
            Address = address,
            Email = email
        };
        customerRepository.Add(newItem);

        return new ResolvedCustomer(null, newItem, type, number, name, address, email);
    }

    /// <summary>Prefijo de los códigos que se ponen a los productos creados al emitir ("PRD-00001").</summary>
    private const string ProductCodePrefix = "PRD-";

    /// <summary>
    /// Vincula cada ítem de una factura o boleta con su producto: por código si se escribió uno, si no por descripción.
    /// Si no existe, lo crea con lo que se vendió (unidad, precio, afectación), como pasa con los clientes, para que
    /// la próxima vez se elija de la lista. Las notas no crean productos: sus ítems son ajustes del original.
    /// </summary>
    /// <param name="document">Comprobante ya calculado.</param>
    /// <param name="companyId">Empresa que emite.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los productos creados (para la actividad).</returns>
    private async Task<List<Product>> LinkProductsAsync(Document document, int companyId, CancellationToken cancellationToken)
    {
        var createdItems = new List<Product>();
        if (document.DocumentType is not (DocumentType.Invoice or DocumentType.Receipt) || document.Items.Count == 0)
        {
            return createdItems;
        }

        var codes = document.Items.Select(i => TextHelper.Clean(i.Code)).Where(c => c is not null).Distinct().ToList();
        var descriptions = document.Items.Select(i => TextHelper.Clean(i.Description)).Where(d => d is not null).Distinct().ToList();
        var existingItems = await productRepository.SearchForItemsAsync(codes, descriptions, cancellationToken);
        var next = await productRepository.AutomaticLastCodeAsync(ProductCodePrefix, cancellationToken);

        foreach (var item in document.Items)
        {
            var code = TextHelper.Clean(item.Code);
            var description = TextHelper.Clean(item.Description);
            var product = (code is null ? null : existingItems.Find(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase)))
                ?? existingItems.Find(p => string.Equals(p.Description, description, StringComparison.OrdinalIgnoreCase))
                ?? createdItems.Find(p => string.Equals(p.Description, description, StringComparison.OrdinalIgnoreCase));
            if (product is null && description is not null)
            {
                // Un código escrito que choca con otro producto no se reutiliza: se le pone uno automático.
                var freeCode = code is not null && code.Length <= 30 && !existingItems.Exists(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase))
                    && !createdItems.Exists(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase));
                product = new Product
                {
                    CompanyId = companyId,
                    Code = freeCode ? code : $"{ProductCodePrefix}{++next:00000}",
                    Description = description,
                    UnitOfMeasure = item.UnitOfMeasure,
                    UnitPrice = item.UnitPrice,
                    Currency = document.Currency,
                    IgvAffectationType = item.IgvAffectationType,
                    IcbperTaxable = item.Icbper > 0,
                    SunatProductCode = item.SunatProductCode
                };
                productRepository.Add(product);
                createdItems.Add(product);
            }

            item.Product = product;
        }

        return createdItems;
    }

    /// <summary>
    /// Documento, nombre y dirección de un cliente escrito al emitir. Null si alguno no es válido.
    /// </summary>
    /// <param name="type">Tipo de documento de identidad (catálogo 06).</param>
    /// <param name="data">Datos escritos del cliente.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <returns>Los datos limpios, o null.</returns>
    private static (string Number, string Name, string Address)? ValidateWrittenCustomer(string type, DocumentCustomerData data, ValidationErrors errors)
    {
        var valid = true;
        var (number, error) = CustomerRules.ValidateDocument(type, data.DocumentNumber);
        if (error is not null)
        {
            errors.SetError("customer.documentNumber", error, CustomerRules.ErrorCode(error));
            valid = false;
        }

        var name = TextHelper.Clean(data.Name);
        if (name is null)
        {
            errors.SetError("customer.name", AppResponseMessages.BusinessErrors.Validation029, AppResponseCodes.Messages.BusinessErrors.Validation029);
            valid = false;
        }
        else if (name.Length > 200)
        {
            errors.SetError("customer.name", AppResponseMessages.BusinessErrors.Validation030, AppResponseCodes.Messages.BusinessErrors.Validation030);
            valid = false;
        }

        var address = TextHelper.Clean(data.Address);
        if (address is { Length: > 250 })
        {
            errors.SetError("customer.address", AppResponseMessages.BusinessErrors.Validation031, AppResponseCodes.Messages.BusinessErrors.Validation031);
            valid = false;
        }

        if (!valid)
        {
            return null;
        }

        return (number, name, address);
    }

    /// <summary>
    /// Fecha y hora de emisión: ahora (hora de Perú) o, si se indicó una fecha anterior, esa fecha con la hora actual.
    /// No puede ser futura ni más antigua que el plazo de envío de SUNAT (<see cref="IssuanceOptions.MaxDelayDays"/>).
    /// </summary>
    /// <param name="requested">Valor de entrada 'requested'.</param>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <returns>El resultado de la operación.</returns>
    private DateTime IssueDate(DateOnly? requested, ValidationErrors errors)
    {
        var now = PeruTime.Now(clock);
        var today = DateOnly.FromDateTime(now);
        if (requested is not { } date || date == today)
        {
            return now;
        }

        var min = today.AddDays(-options.MaxDelayDays);
        if (date > today)
        {
            errors.SetError("issueDate", AppResponseMessages.BusinessErrors.Validation032, AppResponseCodes.Messages.BusinessErrors.Validation032);
        }
        else
        {
            if (date < min)
            {
                errors.SetError("issueDate", AppResponseMessages.ValidationDetails.EmissionDateLimit(options.MaxDelayDays, min.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)), AppResponseCodes.Messages.ValidationDetails.EmissionDateLimit);
            }
        }

        return date.ToDateTime(TimeOnly.FromDateTime(now));
    }

    /// <summary>
    /// Facturas de anticipo del cliente que todavía se pueden descontar.
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="currency">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles.</returns>
    public async Task<ApiResponse<IReadOnlyList<AvailablePrepayment>>> ListPrepaymentsAsync(string customerDocumentNumber, string currency, CancellationToken cancellationToken = default)
    {
        var signedDocument = TextHelper.Clean(customerDocumentNumber);
        var currencyCode = TextHelper.Clean(currency)?.ToUpperInvariant() ?? Currency.Soles;
        if (signedDocument is null)
        {
            return ApiResponse<IReadOnlyList<AvailablePrepayment>>.Ok([], AppResponseMessages.DocumentOperations.AdvancesListed, AppResponseCodes.Messages.DocumentOperations.AdvancesListed);
        }

        var list = await documentRepository.ListAvailablePrepaymentsAsync(signedDocument, currencyCode, cancellationToken);
        return ApiResponse<IReadOnlyList<AvailablePrepayment>>.Ok([.. list.Select(c => new AvailablePrepayment(c.PublicId, DocumentFiles.SeriesNumber(c.Series, c.Number), c.IssueDate,
            c.Currency, c.Total, c.TaxableTotal + c.ExemptTotal + c.NontaxableTotal))], AppResponseMessages.DocumentOperations.AdvancesListed, AppResponseCodes.Messages.DocumentOperations.AdvancesListed);
    }

    /// <summary>
    /// Facturas de anticipo que se descuentan: propias, aceptadas, del mismo cliente y moneda, y no usadas antes.
    /// </summary>
    /// <param name="type">Tipo de comprobante que se emite.</param>
    /// <param name="data">Datos de emisión.</param>
    /// <param name="currency">Moneda de la factura final.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos listos para agregar a la factura.</returns>
    private async Task<List<DocumentPrepayment>> ResolvePrepaymentsAsync(string type, IssuanceData data, string currency, ValidationErrors errors, CancellationToken cancellationToken)
    {
        var result = new List<DocumentPrepayment>();
        var ids = data.Prepayments ?? [];
        if (ids.Count == 0)
        {
            return result;
        }

        if (type != DocumentType.Invoice)
        {
            errors.SetError(PrepaymentField, AppResponseMessages.BusinessErrors.Validation033, AppResponseCodes.Messages.BusinessErrors.Validation033);
            return result;
        }

        if (data.IsPrepayment)
        {
            errors.SetError(PrepaymentField, AppResponseMessages.BusinessErrors.Validation034, AppResponseCodes.Messages.BusinessErrors.Validation034);
            return result;
        }

        if (ids.Distinct().Count() != ids.Count || ids.Count > 20)
        {
            errors.SetError(PrepaymentField, AppResponseMessages.BusinessErrors.Validation035, AppResponseCodes.Messages.BusinessErrors.Validation035);
            return result;
        }

        foreach (var id in ids)
        {
            var prepayment = await documentRepository.GetAsync(id, cancellationToken);
            var (error, errorCode) = await ValidatePrepaymentAsync(prepayment, currency, cancellationToken);
            if (error is not null)
            {
                errors.SetError(PrepaymentField, error, errorCode);
                return [];
            }

            result.Add(new DocumentPrepayment
            {
                PrepaymentId = prepayment.Id,
                Prepayment = prepayment,
                Order = result.Count + 1,
                DocumentType = RelatedDocumentType.PrepaymentInvoice,
                SeriesNumber = DocumentFiles.SeriesNumber(prepayment.Series, prepayment.Number),
                PaymentDate = DateOnly.FromDateTime(prepayment.IssueDate),
                Total = prepayment.Total,
                Taxable = prepayment.TaxableTotal,
                Exempt = prepayment.ExemptTotal,
                Nontaxable = prepayment.NontaxableTotal
            });
        }

        return result;
    }

    /// <summary>
    /// Un anticipo se puede descontar si es una factura de anticipo aceptada, en la misma moneda y no usada antes.
    /// </summary>
    /// <param name="prepayment">Factura de anticipo (null si no existe en la empresa).</param>
    /// <param name="currency">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje de error, o null si se puede descontar.</returns>
    private async Task<(string Message, string Code)> ValidatePrepaymentAsync(Document prepayment, string currency, CancellationToken cancellationToken)
    {
        if (prepayment is null || prepayment.DocumentType != DocumentType.Invoice || !prepayment.IsPrepayment)
        {
            return (AppResponseMessages.AdvanceInvoice.Invalid, AppResponseCodes.Messages.AdvanceInvoice.Invalid);
        }

        var seriesNumber = DocumentFiles.SeriesNumber(prepayment.Series, prepayment.Number);
        if (prepayment.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            return (AppResponseMessages.AdvanceInvoice.NotAccepted(seriesNumber), AppResponseCodes.Messages.AdvanceInvoice.NotAccepted);
        }

        if (prepayment.Currency != currency)
        {
            return (AppResponseMessages.AdvanceInvoice.DifferentCurrency(seriesNumber), AppResponseCodes.Messages.AdvanceInvoice.DifferentCurrency);
        }

        if (await documentRepository.AppliedPrepaymentAsync(prepayment.Id, cancellationToken))
        {
            return (AppResponseMessages.AdvanceInvoice.AlreadyApplied(seriesNumber), AppResponseCodes.Messages.AdvanceInvoice.AlreadyApplied);
        }

        return (null, null);
    }

    /// <summary>
    /// Cuotas de la factura al crédito, numeradas desde 1. El validador revisa montos y fechas.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    private static void AddInstallments(Document document, IssuanceData data)
    {
        if (document.DocumentType != DocumentType.Invoice || document.PaymentTerms != PaymentTerms.Credit || data.Installments is null)
        {
            return;
        }

        var number = 1;
        foreach (var installment in data.Installments)
        {
            document.Installments.Add(new DocumentInstallment
            {
                CompanyId = document.CompanyId,
                Number = number++,
                Amount = installment.Amount,
                DueDate = installment.DueDate
            });
        }
    }

    /// <summary>
    /// Importes de una nota frente al comprobante que modifica. Null si no es una nota o si está bien.
    /// </summary>
    /// <param name="document">Comprobante ya calculado.</param>
    /// <returns>El mensaje de error, o null.</returns>
    private static string ValidateNoteAmounts(Document document)
    {
        if (document.ModifiedDocument is null)
        {
            return null;
        }

        return ValidateNoteAmounts(document, document.ModifiedDocument);
    }

    /// <summary>
    /// Evita que una nota de crédito exceda el documento que modifica, sin depender de tolerancias de SUNAT.
    /// </summary>
    /// <param name="note">Valor de entrada 'note'.</param>
    /// <param name="source">Valor de entrada 'source'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string ValidateNoteAmounts(Document note, Document source)
    {
        if (note.DocumentType != DocumentType.CreditNote)
        {
            return null;
        }

        var amounts = new (string Name, decimal Note, decimal Source)[]
        {
            (AppResponseMessages.ValidationFragments.Total, note.Total, source.Total),
            (AppResponseMessages.ValidationFragments.TaxedOperations, note.TaxableTotal, source.TaxableTotal),
            (AppResponseMessages.ValidationFragments.ExemptOperations, note.ExemptTotal, source.ExemptTotal),
            (AppResponseMessages.ValidationFragments.UnaffectedOperations, note.NontaxableTotal, source.NontaxableTotal),
            (AppResponseMessages.ValidationFragments.FreeOperations, note.FreeTotal, source.FreeTotal),
            (AppResponseMessages.ValidationFragments.ExportOperations, note.ExportTotal, source.ExportTotal),
            (AppResponseMessages.ValidationFragments.Igv, note.TotalIgv, source.TotalIgv),
            (AppResponseMessages.ValidationFragments.Icbper, note.TotalIcbper, source.TotalIcbper)
        };
        var exceeded = amounts.FirstOrDefault(x => x.Note > x.Source);

        return exceeded == default
            ? null
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.CreditNoteExceeds, exceeded.Name, exceeded.Source);
    }

    /// <summary>
    /// Vuelve a revisar el comprobante de origen de una nota con la cuenta bloqueada. Entre la primera validación y el
    /// guardado pudo emitirse otra nota o pedirse su baja (doble clic con otra clave, dos pestañas o dos usuarios a la
    /// vez); sin esta revisión, dos notas de crédito podrían superar juntas el total de la venta.
    /// </summary>
    /// <param name="note">Nota por emitir; si no es nota no se revisa nada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El rechazo que corresponde, o <c>null</c> si la nota todavía procede.</returns>
    private async Task<ApiResponse<DocumentDetail>> RevalidateNoteSourceAsync(Document note, CancellationToken cancellationToken)
    {
        if (note.ModifiedDocument is null)
        {
            return null;
        }

        var source = note.ModifiedDocument;
        var state = (await documentRepository.GetStatusAsync([source.Id], cancellationToken)).GetValueOrDefault(source.Id);
        if (state?.VoidedWithNote is not null)
        {
            return ApiResponse<DocumentDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict182, AppResponseCodes.Messages.BusinessErrors.Conflict182);
        }

        if (state?.VoidingStatus is BatchSubmissionStatus.Generated or BatchSubmissionStatus.Sent or BatchSubmissionStatus.SubmissionError)
        {
            return ApiResponse<DocumentDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        var balanceError = await ValidateCreditNoteBalanceAsync(note, cancellationToken);
        if (balanceError is not null)
        {
            return ApiResponse<DocumentDetail>.Invalid("items", balanceError, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceedsBalance);
        }

        return null;
    }

    /// <summary>
    /// Evita que las notas de crédito de un comprobante sumen más que su total (SUNAT no lo controla entre notas).
    /// </summary>
    /// <param name="note">Nota ya calculada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje de error, o <c>null</c>.</returns>
    private async Task<string> ValidateCreditNoteBalanceAsync(Document note, CancellationToken cancellationToken)
    {
        if (note.DocumentType != DocumentType.CreditNote || note.ModifiedDocument is null)
        {
            return null;
        }

        var source = note.ModifiedDocument;
        var state = (await documentRepository.GetStatusAsync([source.Id], cancellationToken)).GetValueOrDefault(source.Id);
        var issued = state?.CreditNotesTotal ?? 0;
        var balance = source.Total - issued;
        if (balance <= 0)
        {
            return AppResponseMessages.BusinessErrors.Conflict183;
        }

        return note.Total > balance
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.CreditNoteExceedsBalance, note.Total, balance, issued)
            : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="contentType">Valor de entrada 'contentType'.</param>
    /// <param name="withoutFile">Valor de entrada 'withoutFile'.</param>
    /// <param name="codeWithoutFile">Código trazable cuando el archivo no está disponible.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<DownloadFile>> DownloadAsync(Guid publicId, Func<Document, string> path, string contentType, string withoutFile, string codeWithoutFile, CancellationToken cancellationToken)
    {
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null)
        {
            return ApiResponse<DownloadFile>.NotFound(NotFound, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var file = path(document);
        var content = file is null ? null : await storage.ReadAsync(file, cancellationToken);
        if (content is not null)
        {
            await audit.RegisterOperationAsync(AuditActions.DownloadedDocument, document.CompanyId, nameof(Document), document.PublicId.ToString(),
                new { document.DocumentType, document.Series, document.Number, File = contentType == "application/xml" ? "XML" : "CDR" }, cancellationToken);
        }

        return content is null
            ? ApiResponse<DownloadFile>.NotFound(withoutFile, codeWithoutFile)
            : ApiResponse<DownloadFile>.Ok(new DownloadFile(Path.GetFileName(file), contentType, content));
    }

    /// <summary>
    /// Anulación solicitada, notas que lo modifican y documento que modifica (si es nota), para el panel.
    /// </summary>
    /// <param name="c">Comprobante.</param>
    /// <param name="data">Situación leída de la base; <c>null</c> si no tiene anulación ni notas.</param>
    /// <returns>La situación.</returns>
    private static DocumentState State(Document c, DocumentStateData data)
    {
        var modified = !string.IsNullOrWhiteSpace(c.ModifiedDocumentSeries) && c.ModifiedDocumentNumber is { } number
            ? DocumentFiles.SeriesNumber(c.ModifiedDocumentSeries, number)
            : null;

        return DocumentTexts.State(c.Status, modified, data);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static DocumentSummary Summary(Document c)
    {
        return new(
        c.PublicId, c.DocumentType, c.Series, c.Number, DocumentFiles.SeriesNumber(c.Series, c.Number), c.IssueDate,
        c.CustomerDocumentType, c.CustomerDocumentNumber, c.CustomerName, c.Currency, c.Total, c.Status, c.SunatMessage, c.NextAttemptAt);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static DocumentDetail Detail(Document c)
    {
        return new(
        c.PublicId, c.DocumentType, c.Series, c.Number, DocumentFiles.SeriesNumber(c.Series, c.Number), c.IssueDate, c.DueDate,
        c.Currency, c.OperationType, c.CustomerDocumentType, c.CustomerDocumentNumber, c.CustomerName, c.CustomerAddress,
        c.CustomerEmail, c.PaymentTerms, c.TaxableTotal, c.ExemptTotal, c.NontaxableTotal, c.FreeTotal, c.GlobalDiscount,
        c.DiscountsTotal, c.IgvPercentage, c.TotalIgv, c.TotalIcbper, c.TaxesTotal, c.Total, c.AmountInWords,
        c.Observations, c.Status, c.HashCode, c.SunatCode, c.SunatMessage, ReadObservations(c.SunatObservations),
        c.SubmissionAttempts, c.SubmissionDate, c.ResponseDate, c.NextAttemptAt, c.XmlPath is not null, c.CdrPath is not null,
        [.. c.Items.OrderBy(i => i.Order).Select(i => new ItemDetail(
            i.Order, i.Code, i.Description, i.UnitOfMeasure, i.Quantity, i.UnitValue, i.UnitPrice, i.IgvAffectationType,
            i.Discount, i.SaleValue, i.Igv, i.Icbper, i.Total, i.SunatProductCode)
        {
            ListPrice = ItemAmounts.ListPrice(i),
            DiscountWithIgv = ItemAmounts.DiscountWithIgv(i)
        })],
        [.. c.Installments.OrderBy(q => q.Number).Select(q => new InstallmentDetail(q.Number, q.Amount, q.DueDate))])
        {
            ExchangeRate = c.ExchangeRate,
            ExportTotal = c.ExportTotal,
            IsPrepayment = c.IsPrepayment,
            SalePriceTotal = c.SalePriceTotal,
            PrepaymentsTotal = c.PrepaymentsTotal,
            Prepayments = [.. c.Prepayments.OrderBy(a => a.Order).Select(a => new PrepaymentDetail(a.SeriesNumber, a.PaymentDate, a.Total))],
            Detraction = string.IsNullOrWhiteSpace(c.DetractionCode)
                ? null
                : new DetractionDetail(c.DetractionCode, c.DetractionPercentage ?? 0m, c.DetractionAmount ?? 0m, c.AccountDetraction, c.DetractionPaymentMethod),
            Perception = string.IsNullOrWhiteSpace(c.PerceptionCode)
                ? null
                : new PerceptionDetail(c.PerceptionCode, c.PerceptionPercentage ?? 0m, c.PerceptionBase ?? 0m, c.PerceptionAmount ?? 0m, c.TotalPerception ?? 0m),
            Withholding = c.WithholdingAmount is null
                ? null
                : new WithholdingDetail(c.WithholdingPercentage ?? 0m, c.WithholdingBase ?? 0m, c.WithholdingAmount.Value),
            PendingNet = TaxOperations.PendingNet(c)
        };
    }

    /// <summary>Las observaciones del CDR se guardan en JSON en <see cref="Document.SunatObservations"/>.</summary>
    /// <param name="json">Valor de entrada 'json'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static List<ObservationDetail> ReadObservations(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<ObservationDetail>>(json, Json) ?? [];
        }
        catch (JsonException)
        {
            return [new ObservationDetail("0000", json)];
        }
    }
}