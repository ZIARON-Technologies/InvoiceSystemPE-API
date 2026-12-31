using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Envío de comprobantes al servicio web de SUNAT (o de la OSE) y lectura de su respuesta.
/// </summary>
public interface ISunatService
{
    /// <summary>
    /// Comprime el XML firmado, lo envía con <c>sendBill</c> al ambiente de la empresa (beta o producción) e
    /// interpreta la respuesta: CDR, rechazo o error. Nunca lanza por errores de SUNAT ni de red: los devuelve en
    /// <see cref="SunatResponse.Result"/>.
    /// </summary>
    /// <param name="company">Empresa emisora: define el RUC, el ambiente y, si envía por OSE, su dirección.</param>
    /// <param name="document">XML firmado y su nombre de archivo.</param>
    /// <param name="credentials">Usuario y clave SOL de la empresa.</param>
    /// <param name="cancellationToken">Cancela la espera de la respuesta.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatResponse> SendDocumentAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía un lote RA o RC y devuelve el ticket de SUNAT.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatBatchResponse> SendBatchAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el ticket de un lote RA o RC.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="ticket">Valor de entrada 'ticket'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatBatchResponse> QueryTicketAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el CDR de un comprobante previamente registrado (caso SUNAT 1033, solo producción).
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="credentials">Valor de entrada 'credentials'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatResponse> QueryCdrAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default);
}