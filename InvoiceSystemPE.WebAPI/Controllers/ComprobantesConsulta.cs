using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Filtros y paginación para consultar comprobantes de la empresa activa.</summary>
public sealed class ComprobantesConsulta
{
    /// <summary>Tipo de comprobante, por ejemplo 01 o 03.</summary>
    public string TipoDocumento { get; set; }

    /// <summary>Estado del comprobante en SUNAT.</summary>
    public EstadoComprobante? Estado { get; set; }

    /// <summary>Fecha inicial de emisión.</summary>
    public DateOnly? Desde { get; set; }

    /// <summary>Fecha final de emisión.</summary>
    public DateOnly? Hasta { get; set; }

    /// <summary>Serie, número, documento o nombre del cliente.</summary>
    public string Buscar { get; set; }

    /// <summary>Notas o anulación del comprobante (ConNotaCredito, ConNotaDebito, AnulacionEnProceso, AnulacionRechazada).</summary>
    public SituacionComprobanteFiltro? Situacion { get; set; }

    /// <summary>Número de página desde uno.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Cantidad máxima de resultados por página.</summary>
    public int Tamano { get; set; } = 20;
}