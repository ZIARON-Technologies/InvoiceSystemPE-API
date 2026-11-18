using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Envío de comprobantes al servicio web de SUNAT (o de la OSE) y lectura de su respuesta.
/// </summary>
public interface IServicioSunat
{
    /// <summary>
    /// Comprime el XML firmado, lo envía con <c>sendBill</c> al ambiente de la empresa (beta o producción) e
    /// interpreta la respuesta: CDR, rechazo o error. Nunca lanza por errores de SUNAT ni de red: los devuelve en
    /// <see cref="RespuestaSunat.Resultado"/>.
    /// </summary>
    /// <param name="empresa">Empresa emisora: define el RUC, el ambiente y, si envía por OSE, su dirección.</param>
    /// <param name="documento">XML firmado y su nombre de archivo.</param>
    /// <param name="credenciales">Usuario y clave SOL de la empresa.</param>
    /// <param name="cancellationToken">Cancela la espera de la respuesta.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RespuestaSunat> EnviarComprobanteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía un lote RA o RC y devuelve el ticket de SUNAT.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="documento">Valor de entrada 'documento'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RespuestaLoteSunat> EnviarLoteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el ticket de un lote RA o RC.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RespuestaLoteSunat> ConsultarTicketAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el CDR de un comprobante previamente registrado (caso SUNAT 1033, solo producción).
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="documento">Valor de entrada 'documento'.</param>
    /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RespuestaSunat> ConsultarCdrAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default);
}