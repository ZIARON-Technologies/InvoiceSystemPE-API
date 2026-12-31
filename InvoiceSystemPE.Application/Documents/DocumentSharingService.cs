using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>Crea, revoca y consulta enlaces temporales para compartir comprobantes aceptados.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Dependencias inyectadas: repositorios, generador de PDF con logo, auditoría, opciones y reloj.")]
public sealed class DocumentSharingService(
    IDocumentRepository documentRepository,
    IDocumentShareLinkRepository documentShareLinkRepository,
    IUserRepository userRepository,
    IDocumentPdfGenerator pdfGenerator,
    IFileStorage storage,
    IAuditLog audit,
    DocumentSharingOptions options,
    TimeProvider clock) : IDocumentSharingService
{
    /// <summary>Crea un enlace temporal y el URL prellenado para WhatsApp.</summary>
    public async Task<ApiResponse<DocumentShareLinkDetail>> CreateAsync(int companyId, Guid userPublicId, Guid publicId, CancellationToken cancellationToken = default)
    {
        options.Validate();
        var document = await documentRepository.GetAsync(publicId, cancellationToken);
        if (document is null || document.CompanyId != companyId)
        {
            return ApiResponse<DocumentShareLinkDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound001, AppResponseCodes.Messages.BusinessErrors.NotFound001);
        }

        if (document.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            return ApiResponse<DocumentShareLinkDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict009, AppResponseCodes.Messages.BusinessErrors.Conflict009);
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var now = clock.GetUtcNow().UtcDateTime;
        var link = new DocumentShareLink
        {
            CompanyId = companyId,
            DocumentId = document.Id,
            HashToken = Hash(token),
            ExpiresAt = now.AddMinutes(options.ValidityMinutes)
        };
        documentShareLinkRepository.Add(link);
        await documentShareLinkRepository.SaveChangesAsync(cancellationToken);

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        await audit.RegisterAsync(new AuditLog
        {
            CompanyId = companyId,
            UserId = user?.Id,
            Action = AuditActions.CreatedLinkDocument,
            Entity = nameof(Document),
            EntityId = document.PublicId.ToString(),
            Detail = System.Text.Json.JsonSerializer.Serialize(new { document.DocumentType, document.Series, document.Number }),
            Date = now
        }, cancellationToken);

        var documentUrl = DocumentUrl(token);
        var type = DocumentSeriesRules.DocumentTypes.TryGetValue(document.DocumentType, out var name) ? name : AppResponseMessages.DocumentMessages.Message005;
        var message = $"{type} {document.Series}-{document.Number:00000000}: {documentUrl}";
        return ApiResponse<DocumentShareLinkDetail>.Ok(new DocumentShareLinkDetail(link.Id, documentUrl, options.UrlWhatsApp + Uri.EscapeDataString(message), link.ExpiresAt), AppResponseMessages.DocumentOperations.ShareLinkCreated, AppResponseCodes.Messages.DocumentOperations.ShareLinkCreated);
    }

    /// <summary>Revoca un enlace creado para un comprobante de la empresa activa.</summary>
    public async Task<ApiResponse<bool>> RevokeAsync(int companyId, Guid userPublicId, Guid publicIdDocument, long id, CancellationToken cancellationToken = default)
    {
        var link = await documentShareLinkRepository.GetAsync(id, cancellationToken);
        var document = await documentRepository.GetAsync(publicIdDocument, cancellationToken);
        if (link is null || document is null || link.CompanyId != companyId || link.DocumentId != document.Id)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound002, AppResponseCodes.Messages.BusinessErrors.NotFound002);
        }

        if (link.RevokedAt is not null)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict010, AppResponseCodes.Messages.BusinessErrors.Conflict010);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        link.RevokedAt = clock.GetUtcNow().UtcDateTime;
        link.RevokedBy = user?.Id;
        await documentShareLinkRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.RevokedLinkDocument, companyId, nameof(Document), document.PublicId.ToString(),
            new { document.DocumentType, document.Series, document.Number }, cancellationToken);
        return ApiResponse<bool>.Ok(true);
    }

    /// <summary>Consulta el comprobante desde un token público válido.</summary>
    public async Task<ApiResponse<PublicSharedDocument>> GetPublicAsync(string token, CancellationToken cancellationToken = default)
    {
        var link = await ValidLinkAsync(token, cancellationToken);
        if (link is null)
        {
            return ApiResponse<PublicSharedDocument>.NotFound(AppResponseMessages.PublicApi.SharedDocumentUnavailable, AppResponseCodes.Messages.PublicApi.SharedDocumentUnavailable);
        }

        var type = DocumentSeriesRules.DocumentTypes.TryGetValue(link.Document.DocumentType, out var name) ? name : AppResponseMessages.DocumentMessages.Message005;
        return ApiResponse<PublicSharedDocument>.Ok(new PublicSharedDocument(type, $"{link.Document.Series}-{link.Document.Number:00000000}", DateOnly.FromDateTime(link.Document.IssueDate), link.Document.Currency, link.Document.Total, link.ExpiresAt), AppResponseMessages.EndpointOperations.DocumentsSharedGet, AppResponseCodes.Messages.EndpointOperations.DocumentsSharedGet);
    }

    /// <summary>Genera el PDF A4 del comprobante accesible con un token público válido.</summary>
    public async Task<ApiResponse<DownloadFile>> DownloadPublicPdfAsync(string token, CancellationToken cancellationToken = default)
    {
        var link = await ValidLinkAsync(token, cancellationToken);
        if (link is null)
        {
            return ApiResponse<DownloadFile>.NotFound(AppResponseMessages.PublicApi.SharedDocumentUnavailable, AppResponseCodes.Messages.PublicApi.SharedDocumentUnavailable);
        }

        var content = pdfGenerator.Generate(link.Document, link.Document.Company, DocumentPdfFormat.A4,
            await Companies.LogoCompanyService.ReadAsync(storage, link.Document.Company, cancellationToken));
        var name = $"{link.Document.Company.Ruc}-{link.Document.DocumentType}-{link.Document.Series}-{link.Document.Number:00000000}.pdf";
        return ApiResponse<DownloadFile>.Ok(new DownloadFile(name, "application/pdf", content));
    }

    private async Task<DocumentShareLink> ValidLinkAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length != 64)
        {
            return null;
        }

        var link = await documentShareLinkRepository.GetPublicAsync(Hash(token), cancellationToken);
        if (link is null || link.RevokedAt is not null || link.ExpiresAt <= clock.GetUtcNow().UtcDateTime || link.Document.Status is not (DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations))
        {
            return null;
        }

        link.Accesses++;
        link.LastAccessAt = clock.GetUtcNow().UtcDateTime;
        await documentShareLinkRepository.SaveChangesAsync(cancellationToken);
        return link;
    }

    private string DocumentUrl(string token)
    {
        return options.ApplicationUrl + options.DocumentPath.Replace("{token}", token, StringComparison.Ordinal);
    }

    private static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}