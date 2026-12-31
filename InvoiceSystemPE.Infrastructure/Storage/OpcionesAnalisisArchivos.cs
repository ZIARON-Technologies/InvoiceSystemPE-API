namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Configuración del servicio de análisis de archivos.</summary>
public sealed class OpcionesAnalisisArchivos
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Transferencia:AnalisisArchivos";

    /// <summary>Indica si se consulta el servicio de análisis.</summary>
    public bool Habilitado { get; set; }

    /// <summary>Nombre o dirección del servidor clamd privado.</summary>
    public string Servidor { get; set; }

    /// <summary>Puerto TCP del servidor clamd.</summary>
    public int Puerto { get; set; }

    /// <summary>Tiempo máximo de análisis en segundos.</summary>
    public int SegundosEspera { get; set; }
}