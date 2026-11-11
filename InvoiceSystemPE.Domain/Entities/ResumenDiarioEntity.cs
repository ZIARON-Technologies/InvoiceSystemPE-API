using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Resumen diario de boletas y sus notas.</summary>
public class ResumenDiarioEntity : AuditableEntity, IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    /// <summary>Identificador SUNAT: RC-AAAAMMDD-n.</summary>
    public string Identificador { get; set; } = null!;
    /// <summary>Fecha de emisión de los comprobantes incluidos.</summary>
    public DateOnly FechaReferencia { get; set; }
    public DateOnly FechaGeneracion { get; set; }
    public int Correlativo { get; set; }
    /// <summary>Ticket que devuelve SUNAT para consultar el resultado.</summary>
    public string? Ticket { get; set; }
    public EstadoEnvioLote Estado { get; set; } = EstadoEnvioLote.Generado;
    public string? SunatCodigo { get; set; }
    public string? SunatMensaje { get; set; }
    public string? RutaXml { get; set; }
    public string? RutaCdr { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    public int IntentosConsulta { get; set; }
    public DateTime? ProximoIntento { get; set; }

    public EmpresaEntity Empresa { get; set; } = null!;
    public ICollection<ResumenDiarioDetalleEntity> Detalles { get; set; } = [];
}
