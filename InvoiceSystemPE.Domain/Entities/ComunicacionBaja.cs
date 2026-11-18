using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comunicación de baja (anulación) de comprobantes.
/// </summary>
public class ComunicacionBaja : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Identificador SUNAT: RA-AAAAMMDD-n.
    /// </summary>
    public string Identificador { get; set; } = null!;

    /// <summary>
    /// Fecha de emisión de los comprobantes incluidos.
    /// </summary>
    public DateOnly FechaReferencia { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateOnly FechaGeneracion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Correlativo { get; set; }

    /// <summary>
    /// Ticket que devuelve SUNAT para consultar el resultado.
    /// </summary>
    public string Ticket { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public EstadoEnvioLote Estado { get; set; } = EstadoEnvioLote.Generado;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatCodigo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatMensaje { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RutaXml { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RutaCdr { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FechaEnvio { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FechaRespuesta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int IntentosConsulta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ProximoIntento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<ComunicacionBajaDetalle> Detalles { get; set; } = [];
}