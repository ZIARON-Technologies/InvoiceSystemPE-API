using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Servicio REST de SUNAT para enviar una GRE firmada y consultar su constancia.</summary>
public interface ISunatDespatchAdviceService
{
    /// <summary>
    /// Envía la guía firmada al servicio REST de SUNAT (GRE) y espera su respuesta.
    /// </summary>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="document">Guía firmada.</param>
    /// <param name="credentials">Credenciales SUNAT de la empresa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La respuesta de SUNAT.</returns>
    Task<SunatResponse> SendAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default);

    /// <summary>Consulta el procesamiento y CDR de un ticket GRE.</summary>
    Task<SunatResponse> QueryAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default);
}