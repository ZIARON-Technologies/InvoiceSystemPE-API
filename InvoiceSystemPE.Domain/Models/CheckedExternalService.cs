namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de comprobar un servicio externo.</summary>
/// <param name="Name">Nombre del servicio (por ejemplo, <c>sunatBeta</c>).</param>
/// <param name="Enabled">
/// Indica si la aplicación usa el servicio en este ambiente. Un servicio apagado (por ejemplo, una pasarela de pago
/// todavía en pruebas) se comprueba igual si tiene dirección, para saber si responde antes de encenderlo.
/// </param>
/// <param name="Status"><see cref="Available"/>, <see cref="NotAvailable"/> o <see cref="WithoutConfigure"/>.</param>
/// <param name="ResponseMilliseconds">Tiempo de respuesta, cuando se comprobó.</param>
public sealed record CheckedExternalService(string Name, bool Enabled, string Status, long? ResponseMilliseconds)
{
    /// <summary>El servicio respondió.</summary>
    public const string Available = "OK";

    /// <summary>El servicio no respondió a tiempo o respondió con un error del servidor.</summary>
    public const string NotAvailable = "UNAVAILABLE";

    /// <summary>El servicio no tiene dirección en la configuración de este ambiente: no hay nada que comprobar.</summary>
    public const string WithoutConfigure = "NOT_CONFIGURED";
}