using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Envía a SUNAT los comprobantes ya firmados y guarda su resultado. Lo usan la API y el Worker.
/// </summary>
public interface IDocumentSubmitter
{
    /// <summary>
    /// Envía el comprobante y actualiza su estado, su mensaje y su constancia. Devuelve la respuesta de SUNAT, o
    /// <c>null</c> si el comprobante no existe, ya no está por enviar, u otro proceso lo está enviando en este momento.
    /// </summary>
    /// <param name="publicId">Comprobante a enviar.</param>
    /// <param name="manual">
    /// Si lo pidió una persona ("Reenviar"): también envía los que quedaron con error sin reintento automático.
    /// </param>
    /// <param name="cancellationToken">Cancela la espera de SUNAT.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatResponse> SendAsync(Guid publicId, bool manual = false, CancellationToken cancellationToken = default);
}