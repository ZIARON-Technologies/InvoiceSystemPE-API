namespace InvoiceSystemPE.Sunat;

/// <summary>Rutas configurables del servicio REST de Guías de Remisión Electrónica de SUNAT.</summary>
public sealed class SunatDespatchAdviceOptions
{
    /// <summary>
    /// Nombre de la sección de configuración.
    /// </summary>
    public const string Section = "Sunat:Gre";

    /// <summary>URI base del servicio de seguridad OAuth de SUNAT.</summary>
    public string SecurityUrl { get; set; }

    /// <summary>URI base del servicio REST GRE de SUNAT.</summary>
    public string ServiceUrl { get; set; }

    /// <summary>Ruta relativa para obtener el token OAuth.</summary>
    public string TokenPath { get; set; }

    /// <summary>Scope solicitado al servicio OAuth de SUNAT.</summary>
    public string Scope { get; set; }

    /// <summary>Ruta relativa para enviar una GRE firmada.</summary>
    public string SubmissionPath { get; set; }

    /// <summary>Ruta relativa para consultar el CDR de una GRE.</summary>
    public string CdrQueryPath { get; set; }

    /// <summary>Identificador OAuth de la aplicación, obtenido desde User Secrets o Key Vault.</summary>
    public string CustomerId { get; set; }

    /// <summary>Secreto OAuth de la aplicación, obtenido desde User Secrets o Key Vault.</summary>
    public string SecretCustomer { get; set; }

    /// <summary>Tiempo máximo de espera por una respuesta HTTP.</summary>
    public int WaitSeconds { get; set; }
}