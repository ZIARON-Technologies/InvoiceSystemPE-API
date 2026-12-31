using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>Envía al cliente el comprobante electrónico aceptado, con el PDF y el XML adjuntos.</summary>
public interface IDocumentEmailService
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
    Task<ApiResponse<ResponseDestination>> SendAsync(int companyId, Guid userPublicId, Guid publicId, EmailSubmissionRequest request, CancellationToken cancellationToken = default);
}