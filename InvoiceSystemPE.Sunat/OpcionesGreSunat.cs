namespace InvoiceSystemPE.Sunat;

/// <summary>Rutas configurables del servicio REST de Guías de Remisión Electrónica de SUNAT.</summary>
public sealed class OpcionesGreSunat
{
    public const string Seccion = "Sunat:Gre";

    /// <summary>URI base del servicio de seguridad OAuth de SUNAT.</summary>
    public string UrlSeguridad { get; set; }

    /// <summary>URI base del servicio REST GRE de SUNAT.</summary>
    public string UrlServicio { get; set; }

    /// <summary>Ruta relativa para obtener el token OAuth.</summary>
    public string RutaToken { get; set; }

    /// <summary>Scope solicitado al servicio OAuth de SUNAT.</summary>
    public string Scope { get; set; }

    /// <summary>Ruta relativa para enviar una GRE firmada.</summary>
    public string RutaEnvio { get; set; }

    /// <summary>Ruta relativa para consultar el CDR de una GRE.</summary>
    public string RutaConsultaCdr { get; set; }

    /// <summary>Identificador OAuth de la aplicación, obtenido desde User Secrets o Key Vault.</summary>
    public string ClienteId { get; set; }

    /// <summary>Secreto OAuth de la aplicación, obtenido desde User Secrets o Key Vault.</summary>
    public string ClienteSecreto { get; set; }

    /// <summary>Tiempo máximo de espera por una respuesta HTTP.</summary>
    public int SegundosEspera { get; set; }
}