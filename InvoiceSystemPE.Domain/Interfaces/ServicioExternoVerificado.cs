namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de comprobar un servicio externo.</summary>
/// <param name="Nombre">Nombre del servicio (por ejemplo, <c>sunatBeta</c>).</param>
/// <param name="Habilitado">
/// Indica si la aplicación usa el servicio en este ambiente. Un servicio apagado (por ejemplo, una pasarela de pago
/// todavía en pruebas) se comprueba igual si tiene dirección, para saber si responde antes de encenderlo.
/// </param>
/// <param name="Estado"><see cref="Disponible"/>, <see cref="NoDisponible"/> o <see cref="SinConfigurar"/>.</param>
/// <param name="MilisegundosRespuesta">Tiempo de respuesta, cuando se comprobó.</param>
public sealed record ServicioExternoVerificado(string Nombre, bool Habilitado, string Estado, long? MilisegundosRespuesta)
{
    /// <summary>El servicio respondió.</summary>
    public const string Disponible = "OK";

    /// <summary>El servicio no respondió a tiempo o respondió con un error del servidor.</summary>
    public const string NoDisponible = "NO_DISPONIBLE";

    /// <summary>El servicio no tiene dirección en la configuración de este ambiente: no hay nada que comprobar.</summary>
    public const string SinConfigurar = "SIN_CONFIGURAR";
}