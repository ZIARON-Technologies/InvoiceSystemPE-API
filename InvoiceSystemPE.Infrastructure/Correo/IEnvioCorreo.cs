using InvoiceSystemPE.Domain.Correo;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>Correo ya armado con su plantilla, listo para el medio de envío.</summary>
/// <param name="Destinatario">Correo de destino.</param>
/// <param name="Asunto">Asunto.</param>
/// <param name="Html">Cuerpo HTML.</param>
/// <param name="Texto">Cuerpo en texto plano (para clientes de correo que no muestran HTML).</param>
/// <param name="Adjuntos">Archivos adjuntos.</param>
/// <param name="Plantilla">Nombre de la plantilla usada (solo para registros, sin datos del mensaje).</param>
public sealed record CorreoSaliente(string Destinatario, string Asunto, string Html, string Texto, IReadOnlyList<AdjuntoCorreo> Adjuntos, string Plantilla);

/// <summary>
/// Medio de envío (proveedor). Hoy: deshabilitado o carpeta local de desarrollo; el proveedor real (Etapa 7) se agrega
/// como otra implementación, sin tocar las plantillas ni la lógica.
/// </summary>
public interface IEnvioCorreo
{
    /// <summary>Hay un medio configurado.</summary>
    bool Disponible { get; }

    /// <summary>Entrega el correo armado.</summary>
    /// <param name="correo">Correo a entregar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregarlo.</returns>
    Task EnviarAsync(CorreoSaliente correo, CancellationToken cancellationToken = default);
}