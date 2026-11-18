namespace InvoiceSystemPE.Infrastructure.ConsultaDocumentos;

/// <summary>
/// Servicio externo de consulta de RUC y DNI (sección <c>ConsultaDocumentos</c>). Hoy, Decolecta (antes
/// apis.net.pe). Las rutas se configuran por separado para poder sustituir el proveedor sin cambiar código, con
/// <c>Authorization: Bearer &lt;token&gt;</c>. Sin token, la consulta externa queda apagada.
/// </summary>
public sealed class OpcionesConsultaDocumentos
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Seccion = "ConsultaDocumentos";

    /// <summary>
    /// Dirección base del servicio.
    /// </summary>
    public string UrlBase { get; set; }

    /// <summary>
    /// Ruta relativa para consultar el RUC con los datos básicos de SUNAT.
    /// </summary>
    public string RutaRucBasico { get; set; }

    /// <summary>
    /// Ruta relativa para consultar el RUC con datos ampliados. Se reservará para el autollenado de una empresa.
    /// </summary>
    public string RutaRucCompleto { get; set; }

    /// <summary>
    /// Ruta relativa para consultar un DNI en RENIEC.
    /// </summary>
    public string RutaDni { get; set; }

    /// <summary>
    /// Token del servicio. Es un secreto: solo en user-secrets o Key Vault, nunca en appsettings.
    /// </summary>
    public string Token { get; set; }

    /// <summary>
    /// Tiempo máximo de espera, en segundos (corto: el usuario está escribiendo).
    /// </summary>
    public int SegundosEspera { get; set; }

    /// <summary>
    /// Horas que se recuerda una respuesta, para no gastar consultas repitiendo el mismo documento.
    /// </summary>
    public int HorasCache { get; set; }
}