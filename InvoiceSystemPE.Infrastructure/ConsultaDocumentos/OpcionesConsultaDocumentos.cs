namespace InvoiceSystemPE.Infrastructure.ConsultaDocumentos;

/// <summary>
/// Servicio externo de consulta de RUC y DNI (sección <c>ConsultaDocumentos</c>). Hoy, Decolecta (antes
/// apis.net.pe): <c>GET /v1/sunat/ruc?numero=</c> y <c>GET /v1/reniec/dni?numero=</c> con
/// <c>Authorization: Bearer &lt;token&gt;</c>. Sin token, la consulta externa queda apagada.
/// </summary>
public sealed class OpcionesConsultaDocumentos
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "ConsultaDocumentos";

    /// <summary>Dirección base del servicio.</summary>
    public string UrlBase { get; set; } = "https://api.decolecta.com/";

    /// <summary>Token del servicio. Es un secreto: solo en user-secrets o Key Vault, nunca en appsettings.</summary>
    public string? Token { get; set; }

    /// <summary>Tiempo máximo de espera, en segundos (corto: el usuario está escribiendo).</summary>
    public int SegundosEspera { get; set; } = 8;

    /// <summary>Horas que se recuerda una respuesta, para no gastar consultas repitiendo el mismo documento.</summary>
    public int HorasCache { get; set; } = 24;
}