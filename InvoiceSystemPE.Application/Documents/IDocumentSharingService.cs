using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>Crea, revoca y consulta enlaces temporales para compartir comprobantes aceptados.</summary>
public interface IDocumentSharingService
{
    /// <summary>Crea un enlace temporal y el URL prellenado para WhatsApp.</summary>
    Task<ApiResponse<DocumentShareLinkDetail>> CreateAsync(int companyId, Guid userPublicId, Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Revoca un enlace creado para un comprobante de la empresa activa.</summary>
    Task<ApiResponse<bool>> RevokeAsync(int companyId, Guid userPublicId, Guid publicIdDocument, long id, CancellationToken cancellationToken = default);

    /// <summary>Consulta el comprobante desde un token público válido.</summary>
    Task<ApiResponse<PublicSharedDocument>> GetPublicAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Genera el PDF A4 del comprobante accesible con un token público válido.</summary>
    Task<ApiResponse<DownloadFile>> DownloadPublicPdfAsync(string token, CancellationToken cancellationToken = default);
}