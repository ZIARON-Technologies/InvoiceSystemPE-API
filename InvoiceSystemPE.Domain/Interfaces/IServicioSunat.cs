using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Envío de comprobantes al servicio web de SUNAT (o de la OSE) y lectura de su respuesta.</summary>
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
    Task<RespuestaSunat> EnviarComprobanteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default);
}