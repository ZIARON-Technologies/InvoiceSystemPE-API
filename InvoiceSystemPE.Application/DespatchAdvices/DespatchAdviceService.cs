using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Registro y consulta de GRE de la empresa activa.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class DespatchAdviceService(IDespatchAdviceRepository despatchAdviceRepository, IDocumentSeriesRepository documentSeriesRepository, IDocumentRepository documentRepository, ISunatCredentials credentials, IDespatchAdviceXmlGenerator generator, ISunatDespatchAdviceService sunat, IFileStorage storage, IDespatchAdvicePdfGenerator pdfGenerator, ISunatCatalogRepository catalogs, IUbigeoRepository ubigeos, ICompanyRepository companyRepository, ISubscriptionService subscriptions, IAuditLog audit, TimeProvider clock) : IDespatchAdviceService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    public async Task<ApiResponse<DespatchAdviceDetail>> CreatePublicAsync(int companyId, DespatchAdviceData data, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(data?.IdempotencyKey))
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("idempotencyKey", AppResponseMessages.PublicApi.GuideIdempotencyRequired, AppResponseCodes.Messages.PublicApi.GuideIdempotencyRequired);
        }

        return await CreateAsync(companyId, data, cancellationToken);
    }

    private const string Message = AppResponseMessages.SharedErrors.GuideNotFound;

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<DespatchAdviceDetail>> CreateAsync(int companyId, DespatchAdviceData data, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(data);
        if (companyId <= 0)
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("company", AppResponseMessages.BusinessErrors.Validation050, AppResponseCodes.Messages.BusinessErrors.Validation050);
        }

        if (data.Type is not (DespatchAdviceType.Sender or DespatchAdviceType.Carrier))
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("type", AppResponseMessages.BusinessErrors.Validation051, AppResponseCodes.Messages.BusinessErrors.Validation051);
        }

        var series = data.Series?.Trim().ToUpperInvariant();
        var prefix = data.Type == DespatchAdviceType.Sender ? "T" : "V";
        if (string.IsNullOrWhiteSpace(series) || series.Length != 4 || !series.StartsWith(prefix, StringComparison.Ordinal))
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("series", AppResponseMessages.ValidationDetails.GuideSeriesPrefix(prefix), AppResponseCodes.Messages.ValidationDetails.GuideSeriesPrefix);
        }

        // Idempotencia: si ya se registró una guía con la misma clave (doble clic, reintento por corte de red), se
        // devuelve esa misma guía en lugar de crear otra y consumir un número de la serie.
        var idempotencyKey = data.IdempotencyKey?.Trim();
        if (idempotencyKey is { Length: > 80 })
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("idempotencyKey", AppResponseMessages.BusinessErrors.Validation009, AppResponseCodes.Messages.BusinessErrors.Validation009);
        }

        var fingerprint = string.IsNullOrWhiteSpace(idempotencyKey) ? null : RequestFingerprint.Calculate(data);
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await despatchAdviceRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return existing.IdempotencyFingerprint == fingerprint ? ApiResponse<DespatchAdviceDetail>.Ok(Map(existing), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated) : ApiResponse<DespatchAdviceDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict019, AppResponseCodes.Messages.BusinessErrors.Conflict019);
            }
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<DespatchAdviceDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        var allowed = await subscriptions.CanIssueAsync(companyId, cancellationToken);
        if (!allowed.Status)
        {
            return ApiResponse<DespatchAdviceDetail>.Forbidden(allowed.Message, allowed.MessageCode);
        }

        var now = PeruTime.Now(clock);
        var today = DateOnly.FromDateTime(now);
        var errors = DespatchAdviceRules.Validate(data, today, company.Ruc);
        var isSender = data.Type == DespatchAdviceType.Sender;
        if (isSender && !errors.ContainsKey("transferReason")
            && !await catalogs.IsValidAsync(DespatchAdviceRules.ReasonCatalog, data.TransferReason.Trim(), today, cancellationToken))
        {
            errors.AddError("transferReason", AppResponseMessages.BusinessErrors.Validation052, AppResponseCodes.Messages.BusinessErrors.Validation052);
        }

        foreach (var (field, point, text) in new[] { ("departure.ubigeo", data.Departure, AppResponseMessages.ValidationFragments.Departure), ("arrival.ubigeo", data.Arrival, AppResponseMessages.ValidationFragments.Arrival) })
        {
            if (!errors.ContainsKey(field) && await ubigeos.GetAsync(point.Ubigeo.Trim(), cancellationToken) is null)
            {
                errors.AddError(field, AppResponseMessages.Dynamic.DistrictNotFound(text), AppResponseCodes.Messages.Dynamic.DistrictNotFound);
            }
        }

        if (errors.Count > 0)
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid(errors);
        }

        var requiresVehicle = DespatchAdviceRules.RequiresVehicle(data);
        var requiresCarrier = DespatchAdviceRules.RequiresCarrier(data);
        var requiresEstablishments = DespatchAdviceRules.RequiresEstablishments(data);

        var documentType = ((byte)data.Type).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        var seriesConfigured = await documentSeriesRepository.GetAsync(documentType, series, cancellationToken);
        if (seriesConfigured is null || !seriesConfigured.Active)
        {
            return ApiResponse<DespatchAdviceDetail>.Invalid("series", AppResponseMessages.BusinessErrors.Validation053, AppResponseCodes.Messages.BusinessErrors.Validation053);
        }

        // En los motivos 02, 04, 07 y 18 el destinatario es la propia empresa (SUNAT ERR-2554).
        var recipient = DespatchAdviceRules.CompanyIsRecipient(data)
            ? new DespatchAdvicePart(IdentityDocumentType.Ruc, company.Ruc, company.LegalName)
            : data.Recipient;
        var provider = DespatchAdviceRules.RequiresProvider(data) ? data.Provider : null;
        var buyer = DespatchAdviceRules.RequiresBuyer(data) ? data.Buyer : null;
        var sender = isSender ? null : data.Sender;
        var paysThirdParty = !isSender && data.FreightPayer?.Trim() == DespatchAdviceRules.PaysThirdParty;
        var driver = requiresVehicle ? data.Driver : null;

        string freightPayer;
        if (paysThirdParty)
        {
            freightPayer = isSender ? null : DespatchAdviceRules.PaysThirdParty;
        }
        else
        {
            freightPayer = isSender ? null : DespatchAdviceRules.PaysSender;
        }

        string carrierMtcRecord;
        if (isSender)
        {
            carrierMtcRecord = requiresCarrier
                ? Clean(data.Carrier.MtcRecord)?.ToUpperInvariant()
                : null;
        }
        else
        {
            carrierMtcRecord = requiresCarrier
                ? Clean(data.Carrier.MtcRecord)?.ToUpperInvariant()
                : (Clean(data.MtcRecord)?.ToUpperInvariant());
        }

        var despatchAdvice = new DespatchAdvice
        {
            CompanyId = companyId,
            Type = data.Type,
            Series = series,
            IssueDate = now,
            TransferStartDate = data.TransferStartDate,
            TransferReason = isSender ? data.TransferReason.Trim() : string.Empty,
            ReasonDescription = isSender && data.TransferReason.Trim() == DespatchAdviceRules.OtherReason ? data.ReasonDescription.Trim() : null,
            TransportMode = isSender ? data.TransportMode.Trim() : string.Empty,
            LM1Vehicle = isSender && data.LM1Vehicle,
            Observations = Clean(data.Observations),
            RecipientDocumentType = recipient.DocumentType.Trim(),
            RecipientDocumentNumber = recipient.DocumentNumber.Trim(),
            RecipientName = recipient.Name.Trim(),
            ProviderDocumentType = provider?.DocumentType.Trim(),
            ProviderDocumentNumber = provider?.DocumentNumber.Trim(),
            ProviderName = provider?.Name.Trim(),
            BuyerDocumentType = buyer?.DocumentType.Trim(),
            BuyerDocumentNumber = buyer?.DocumentNumber.Trim(),
            BuyerName = buyer?.Name.Trim(),
            SenderDocumentType = sender?.DocumentType.Trim(),
            SenderDocumentNumber = sender?.DocumentNumber.Trim(),
            SenderName = sender?.Name.Trim(),
            FreightPayer = freightPayer,
            PayerDocumentType = paysThirdParty ? data.Payer.DocumentType.Trim() : null,
            PayerDocumentNumber = paysThirdParty ? data.Payer.DocumentNumber.Trim() : null,
            PayerName = paysThirdParty ? data.Payer.Name.Trim() : null,
            DepartureAddress = data.Departure.Address.Trim(),
            DepartureUbigeo = data.Departure.Ubigeo.Trim(),
            DepartureEstablishmentCode = requiresEstablishments ? data.Departure.EstablishmentCode.Trim() : null,
            ArrivalAddress = data.Arrival.Address.Trim(),
            ArrivalUbigeo = data.Arrival.Ubigeo.Trim(),
            ArrivalEstablishmentCode = requiresEstablishments ? data.Arrival.EstablishmentCode.Trim() : null,
            CarrierRuc = requiresCarrier ? data.Carrier.Ruc.Trim() : null,
            CarrierLegalName = requiresCarrier ? data.Carrier.LegalName.Trim() : null,
            CarrierMtcRecord = carrierMtcRecord,
            VehiclePlate = requiresVehicle ? DespatchAdviceRules.NormalizePlate(data.VehiclePlate) : null,
            DriverDocumentType = driver?.DocumentType.Trim(),
            DriverDocumentNumber = driver?.DocumentNumber.Trim().ToUpperInvariant(),
            DriverNames = driver?.Names.Trim(),
            DriverSurnames = driver?.Surnames.Trim(),
            DriverLicense = driver?.License.Trim().ToUpperInvariant(),
            IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey,
            IdempotencyFingerprint = fingerprint,
            GrossWeight = data.GrossWeight,
            WeightUnit = data.WeightUnit.Trim().ToUpperInvariant(),
            Items = [.. data.Items.Select((x, i) => new DespatchAdviceLine { CompanyId = companyId, Order = (short)(i + 1), Code = Clean(x.Code), Description = x.Description.Trim(), UnitOfMeasure = Clean(x.UnitOfMeasure)?.ToUpperInvariant() ?? "NIU", Quantity = x.Quantity })],
            Documents = [.. (data.Documents ?? []).Select((x, i) => new DespatchAdviceRelatedDocument { CompanyId = companyId, Order = (short)(i + 1), DocumentType = x.DocumentType.Trim(), Number = x.Number.Trim().ToUpperInvariant(), IssuerRuc = Clean(x.IssuerRuc) })]
        };
        await using var transaction = await documentRepository.StartTransactionAsync(cancellationToken);
        await documentRepository.BlockAccountAsync(company.AccountId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(idempotencyKey) && await despatchAdviceRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken) is { } repeated)
        {
            return repeated.IdempotencyFingerprint == fingerprint ? ApiResponse<DespatchAdviceDetail>.Ok(Map(repeated), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated) : ApiResponse<DespatchAdviceDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict019, AppResponseCodes.Messages.BusinessErrors.Conflict019);
        }

        allowed = await subscriptions.CanIssueAsync(companyId, cancellationToken);
        if (!allowed.Status)
        {
            return ApiResponse<DespatchAdviceDetail>.Forbidden(allowed.Message, allowed.MessageCode);
        }

        despatchAdvice.Number = await documentSeriesRepository.TakeNumberNextAsync(seriesConfigured.Id, cancellationToken);
        despatchAdviceRepository.Add(despatchAdvice);
        if (!await despatchAdviceRepository.SaveChangesAsync(cancellationToken))
        {
            return ApiResponse<DespatchAdviceDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict020, AppResponseCodes.Messages.BusinessErrors.Conflict020);
        }

        await audit.RegisterOperationAsync(AuditActions.IssuedDespatchAdvice, companyId, nameof(DespatchAdvice), despatchAdvice.PublicId.ToString(), new { despatchAdvice.Type, despatchAdvice.Series, despatchAdvice.Number }, cancellationToken);
        await transaction.ConfirmAsync(cancellationToken);
        return ApiResponse<DespatchAdviceDetail>.Ok(Map(despatchAdvice), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated);
    }

    /// <summary>Lista GRE de la empresa activa.</summary>
    public async Task<ApiResponse<Page<DespatchAdviceSummary>>> SearchAsync(DespatchAdviceType? type, DespatchAdviceStatus? status, DateOnly? from, DateOnly? until, string search, int page, int size, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 100);
        var (items, total) = await despatchAdviceRepository.SearchAsync(type, status, from, until, search, page, size, cancellationToken);
        return ApiResponse<Page<DespatchAdviceSummary>>.Ok(new Page<DespatchAdviceSummary>([.. items.Select(x => new DespatchAdviceSummary(x.PublicId, x.Type, x.Series, x.Number, x.TransferStartDate, x.RecipientName, x.Status, x.SunatMessage))], total, page, size), AppResponseMessages.DocumentOperations.GuidesListed, AppResponseCodes.Messages.DocumentOperations.GuidesListed);
    }

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DespatchAdviceDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var despatchAdvice = await despatchAdviceRepository.GetAsync(publicId, cancellationToken);
        return despatchAdvice is null ? ApiResponse<DespatchAdviceDetail>.NotFound(Message, AppResponseCodes.Messages.SharedErrors.GuideNotFound) : ApiResponse<DespatchAdviceDetail>.Ok(Map(despatchAdvice), AppResponseMessages.DocumentOperations.GuideRetrieved, AppResponseCodes.Messages.DocumentOperations.GuideRetrieved);
    }

    /// <summary>
    /// Envía a SUNAT una guía pendiente y guarda la respuesta.
    /// </summary>
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La guía con su estado actualizado.</returns>
    public async Task<ApiResponse<DespatchAdviceDetail>> SendAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var despatchAdvice = await despatchAdviceRepository.GetForSendAsync(publicId, cancellationToken);
        if (despatchAdvice is null)
        {
            return ApiResponse<DespatchAdviceDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        if (despatchAdvice.Status is DespatchAdviceStatus.Accepted or DespatchAdviceStatus.AcceptedWithObservations)
        {
            return ApiResponse<DespatchAdviceDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict021, AppResponseCodes.Messages.BusinessErrors.Conflict021);
        }

        using var access = await credentials.GetAsync(despatchAdvice.Company, cancellationToken);
        if (access is null)
        {
            return ApiResponse<DespatchAdviceDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict022, AppResponseCodes.Messages.BusinessErrors.Conflict022);
        }

        SunatResponse response;
        if (!string.IsNullOrWhiteSpace(despatchAdvice.SunatTicket))
        {
            response = await sunat.QueryAsync(despatchAdvice.Company, despatchAdvice.SunatTicket, access, cancellationToken);
        }
        else
        {
            var document = generator.GenerateSigned(despatchAdvice, despatchAdvice.Company, access.Certificate);
            despatchAdvice.Status = DespatchAdviceStatus.Sent;
            despatchAdvice.SubmissionDate = clock.GetUtcNow().UtcDateTime;
            despatchAdvice.SubmissionAttempts++;
            despatchAdvice.XmlPath = $"{despatchAdvice.Company.Ruc}/gre/{document.FileName}.xml";
            despatchAdvice.HashCode = document.Hash;
            await storage.SaveAsync(despatchAdvice.XmlPath, document.Xml, cancellationToken);
            response = await sunat.SendAsync(despatchAdvice.Company, document, access, cancellationToken);
        }
        despatchAdvice.SunatCode = response.Code;
        despatchAdvice.QrLink = response.QrLink ?? despatchAdvice.QrLink;
        despatchAdvice.SunatMessage = response.Message;
        despatchAdvice.ResponseDate = clock.GetUtcNow().UtcDateTime;
        if (response.Result == SubmissionResult.InProcess)
        {
            despatchAdvice.SunatTicket = response.Code;
            despatchAdvice.NextAttemptAt = clock.GetUtcNow().UtcDateTime.AddMinutes(1);
        }

        if (response.Cdr is not null)
        {
            despatchAdvice.CdrPath = $"{despatchAdvice.Company.Ruc}/gre/R-{despatchAdvice.Series}-{despatchAdvice.Number}.zip";
            await storage.SaveAsync(despatchAdvice.CdrPath, response.Cdr, cancellationToken);
        }

        despatchAdvice.Status = response.Result switch
        {
            SubmissionResult.InProcess => DespatchAdviceStatus.Sent,
            SubmissionResult.Accepted => DespatchAdviceStatus.Accepted,
            SubmissionResult.AcceptedWithObservations => DespatchAdviceStatus.AcceptedWithObservations,
            SubmissionResult.Rejected => DespatchAdviceStatus.Rejected,
            _ => DespatchAdviceStatus.SubmissionError
        };
        if (despatchAdvice.Status == DespatchAdviceStatus.SubmissionError)
        {
            despatchAdvice.NextAttemptAt = clock.GetUtcNow().UtcDateTime.AddMinutes(Math.Min(30, Math.Max(1, despatchAdvice.SubmissionAttempts)));
        }
        await despatchAdviceRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse<DespatchAdviceDetail>.Ok(Map(despatchAdvice), AppResponseMessages.DocumentOperations.GuideProcessed, AppResponseCodes.Messages.DocumentOperations.GuideProcessed);
    }

    /// <summary>
    /// XML firmado tal como se envió a SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<DownloadFile>> DownloadXmlAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return DownloadAsync(publicId, x => x.XmlPath, "application/xml", AppResponseMessages.Availability.GuideXmlUnavailable, AppResponseCodes.Messages.Availability.GuideXmlUnavailable, cancellationToken);
    }

    /// <summary>
    /// Constancia de recepción (CDR) de SUNAT, en el ZIP que devolvió.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<DownloadFile>> DownloadCdrAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return DownloadAsync(publicId, x => x.CdrPath, "application/zip", AppResponseMessages.Availability.GuideCdrUnavailable, AppResponseCodes.Messages.Availability.GuideCdrUnavailable, cancellationToken);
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
        var despatchAdvice = await despatchAdviceRepository.GetForSendAsync(publicId, cancellationToken);
        if (despatchAdvice is null)
        {
            return ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        var reason = await catalogs.SearchAsync(DespatchAdviceRules.ReasonCatalog, despatchAdvice.TransferReason, cancellationToken);
        var content = pdfGenerator.Generate(despatchAdvice, despatchAdvice.Company, format, reason?.Description);
        var extension = format == DocumentPdfFormat.Ticket ? "ticket.pdf" : "pdf";
        return ApiResponse<DownloadFile>.Ok(new DownloadFile($"{despatchAdvice.Company.Ruc}-{(byte)despatchAdvice.Type:00}-{despatchAdvice.Series}-{despatchAdvice.Number}.{extension}", "application/pdf", content));
    }

    /// <summary>Obtiene el archivo de la guía o devuelve el código de indisponibilidad correspondiente.</summary>
    private async Task<ApiResponse<DownloadFile>> DownloadAsync(Guid publicId, Func<DespatchAdvice, string> path, string contentType, string withoutFile, string codeWithoutFile, CancellationToken cancellationToken)
    {
        var despatchAdvice = await despatchAdviceRepository.GetAsync(publicId, cancellationToken);
        if (despatchAdvice is null)
        {
            return ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        var location = path(despatchAdvice);
        if (string.IsNullOrWhiteSpace(location))
        {
            return ApiResponse<DownloadFile>.Conflict(withoutFile, codeWithoutFile);
        }

        var content = await storage.ReadAsync(location, cancellationToken);
        return content is null
            ? ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound012, AppResponseCodes.Messages.BusinessErrors.NotFound012)
            : ApiResponse<DownloadFile>.Ok(new DownloadFile(Path.GetFileName(location), contentType, content));
    }

    private static string Clean(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DespatchAdvicePart Part(string type, string number, string name)
    {
        return string.IsNullOrWhiteSpace(number) ? null : new DespatchAdvicePart(type, number, name);
    }

    private static DespatchAdviceDetail Map(DespatchAdvice x) => new()
    {
        PublicId = x.PublicId,
        Type = x.Type,
        Series = x.Series,
        Number = x.Number,
        IssueDate = x.IssueDate,
        TransferStartDate = x.TransferStartDate,
        TransferReason = x.TransferReason,
        ReasonDescription = x.ReasonDescription,
        TransportMode = x.TransportMode,
        LM1Vehicle = x.LM1Vehicle,
        Observations = x.Observations,
        Recipient = Part(x.RecipientDocumentType, x.RecipientDocumentNumber, x.RecipientName),
        Provider = Part(x.ProviderDocumentType, x.ProviderDocumentNumber, x.ProviderName),
        Buyer = Part(x.BuyerDocumentType, x.BuyerDocumentNumber, x.BuyerName),
        Sender = Part(x.SenderDocumentType, x.SenderDocumentNumber, x.SenderName),
        FreightPayer = x.FreightPayer,
        Payer = Part(x.PayerDocumentType, x.PayerDocumentNumber, x.PayerName),
        Departure = new DespatchAdvicePoint(x.DepartureUbigeo, x.DepartureAddress, x.DepartureEstablishmentCode),
        Arrival = new DespatchAdvicePoint(x.ArrivalUbigeo, x.ArrivalAddress, x.ArrivalEstablishmentCode),
        Carrier = x.CarrierRuc is null && x.CarrierMtcRecord is null
            ? null
            : new DespatchAdviceCarrier(x.CarrierRuc, x.CarrierLegalName, x.CarrierMtcRecord),
        VehiclePlate = x.VehiclePlate,
        Driver = x.DriverDocumentNumber is null
            ? null
            : new DespatchAdviceDriver(x.DriverDocumentType, x.DriverDocumentNumber, x.DriverNames, x.DriverSurnames, x.DriverLicense),
        Documents = [.. x.Documents.OrderBy(d => d.Order).Select(d => new DespatchAdviceRelatedDocumentInput(d.DocumentType, d.Number, d.IssuerRuc))],
        Items = [.. x.Items.OrderBy(i => i.Order).Select(i => new DespatchAdviceItemData(i.Code, i.Description, i.UnitOfMeasure, i.Quantity))],
        GrossWeight = x.GrossWeight,
        WeightUnit = x.WeightUnit,
        Status = x.Status,
        SunatCode = x.SunatCode,
        SunatMessage = x.SunatMessage,
        SubmissionDate = x.SubmissionDate,
        HasXml = !string.IsNullOrWhiteSpace(x.XmlPath),
        HasCdr = !string.IsNullOrWhiteSpace(x.CdrPath),
        QrLink = x.QrLink
    };
}