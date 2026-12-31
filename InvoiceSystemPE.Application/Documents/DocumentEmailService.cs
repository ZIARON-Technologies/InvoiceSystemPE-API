using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>Envía al cliente el comprobante electrónico aceptado, con el PDF y el XML adjuntos.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Dependencias inyectadas: repositorios, generador de PDF con logo, correo, auditoría y reloj.")]
public sealed class DocumentEmailService(
    IDocumentRepository documentRepository,
    ICompanyRepository companyRepository,
    IUserRepository userRepository,
    IDocumentPdfGenerator pdfGenerator,
    IFileStorage storage,
    IEmailService email,
    IAuditLog audit,
    TimeProvider clock) : IDocumentEmailService
{
    /// <summary>
    /// Envía el comprobante de la empresa activa. Solo comprobantes aceptados por SUNAT (con o sin observaciones);
    /// 409 si no hay medio de correo configurado.
    /// </summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="userPublicId">Quien lo envía (auditoría).</param>
    /// <param name="publicId">Comprobante.</param>
    /// <param name="request">Correo de destino (opcional).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El correo al que se envió.</returns>
    public async Task<ApiResponse<ResponseDestination>> SendAsync(int companyId, Guid userPublicId, Guid publicId, EmailSubmissionRequest request, CancellationToken cancellationToken = default)
    {
        if (!email.Available)
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict012, AppResponseCodes.Messages.BusinessErrors.Conflict012);
        }

        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null || document.CompanyId != companyId)
        {
            return ApiResponse<ResponseDestination>.NotFound(AppResponseMessages.BusinessErrors.NotFound001, AppResponseCodes.Messages.BusinessErrors.NotFound001);
        }

        if (document.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict013, AppResponseCodes.Messages.BusinessErrors.Conflict013);
        }

        var destination = AccountRules.NormalizeEmail(string.IsNullOrWhiteSpace(request?.Email) ? document.CustomerEmail : request.Email);
        if (!AccountRules.IsValidEmail(destination))
        {
            return ApiResponse<ResponseDestination>.Invalid("email", AppResponseMessages.BusinessErrors.Validation036, AppResponseCodes.Messages.BusinessErrors.Validation036);
        }

        var company = await companyRepository.GetAsync(document.CompanyId, cancellationToken);
        var xml = document.XmlPath is null ? null : await storage.ReadAsync(document.XmlPath, cancellationToken);
        if (company is null || xml is null)
        {
            return ApiResponse<ResponseDestination>.Conflict(AppResponseMessages.BusinessErrors.Conflict014, AppResponseCodes.Messages.BusinessErrors.Conflict014);
        }

        var seriesNumber = $"{document.Series}-{document.Number:00000000}";
        var baseName = $"{company.Ruc}-{document.DocumentType}-{seriesNumber}";
        var pdf = pdfGenerator.Generate(document, company, DocumentPdfFormat.A4, await Companies.LogoCompanyService.ReadAsync(storage, company, cancellationToken));
        var type = DocumentSeriesRules.DocumentTypes.TryGetValue(document.DocumentType, out var typeName) ? typeName : AppResponseMessages.DocumentMessages.Message005;

        await email.SendAsync(new DocumentEmail(
            destination,
            document.CustomerName,
            company.LegalName,
            company.Ruc,
            type,
            seriesNumber,
            DateOnly.FromDateTime(document.IssueDate),
            document.Currency,
            document.Total,
            [new EmailAttachment($"{baseName}.pdf", "application/pdf", pdf), new EmailAttachment($"{baseName}.xml", "application/xml", xml)]),
            cancellationToken);

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        await audit.RegisterAsync(new AuditLog
        {
            AccountId = company.AccountId,
            CompanyId = company.Id,
            UserId = user?.Id,
            Action = AuditActions.SentEmailDocument,
            Entity = nameof(Document),
            EntityId = document.PublicId.ToString(),
            Detail = System.Text.Json.JsonSerializer.Serialize(new { document.DocumentType, document.Series, document.Number }),
            Date = clock.GetUtcNow().UtcDateTime
        }, cancellationToken);

        return ApiResponse<ResponseDestination>.Ok(new ResponseDestination(destination), AppResponseMessages.DocumentOperations.EmailRequestProcessed, AppResponseCodes.Messages.DocumentOperations.EmailRequestProcessed);
    }
}