using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Servicio REST de SUNAT para enviar una GRE firmada y consultar su constancia.</summary>
public interface IServicioGreSunat
{
    Task<RespuestaSunat> EnviarAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default);

    /// <summary>Consulta el procesamiento y CDR de un ticket GRE.</summary>
    Task<RespuestaSunat> ConsultarAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default);
}