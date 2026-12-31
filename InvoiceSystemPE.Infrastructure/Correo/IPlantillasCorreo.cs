using InvoiceSystemPE.Domain.Correo;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>Contrato para armar cada correo (asunto, HTML, texto y adjuntos) a partir de su mensaje.</summary>
public interface IPlantillasCorreo
{
    /// <summary>Arma el correo listo para enviar.</summary>
    /// <param name="mensaje">Mensaje con sus datos.</param>
    /// <returns>Asunto, HTML, texto y adjuntos.</returns>
    CorreoSaliente Armar(MensajeCorreo mensaje);
}