using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Bitácora de cada intento de comunicación con SUNAT u OSE.</summary>
public class EnvioSunat : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    // Se llena uno de los tres, según lo que se envió.
    public long? ComprobanteId { get; set; }
    public long? ResumenDiarioId { get; set; }
    public long? ComunicacionBajaId { get; set; }
    public OperacionSunat Operacion { get; set; }
    public DateTime Fecha { get; set; }
    public bool Exitoso { get; set; }
    public string? Codigo { get; set; }
    public string? Mensaje { get; set; }
    public int DuracionMs { get; set; }

    public Comprobante? Comprobante { get; set; }
    public ResumenDiario? ResumenDiario { get; set; }
    public ComunicacionBaja? ComunicacionBaja { get; set; }
}