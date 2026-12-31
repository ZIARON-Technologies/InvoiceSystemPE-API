namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de comprobar un servicio externo.</summary>
/// <param name="Nombre">Nombre del servicio (por ejemplo, <c>sunatBeta</c>).</param>
/// <param name="Estado"><see cref="Disponible"/>, <see cref="NoDisponible"/> o <see cref="SinConfigurar"/>.</param>
/// <param name="MilisegundosRespuesta">Tiempo de respuesta, cuando se comprobó.</param>
public sealed record ServicioExternoVerificado(string Nombre, string Estado, long? MilisegundosRespuesta)
{
    /// <summary>El servicio respondió.</summary>
    public const string Disponible = "OK";

    /// <summary>El servicio no respondió a tiempo o respondió con un error del servidor.</summary>
    public const string NoDisponible = "NO_DISPONIBLE";

    /// <summary>El servicio está apagado o sin dirección en la configuración de este ambiente.</summary>
    public const string SinConfigurar = "SIN_CONFIGURAR";
}