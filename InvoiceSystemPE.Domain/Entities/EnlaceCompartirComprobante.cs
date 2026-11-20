using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Acceso temporal, revocable y público a la representación impresa de un comprobante. Solo se persiste el hash del
/// token; el valor que viaja en el enlace se muestra una única vez al crearlo.
/// </summary>
public sealed class EnlaceCompartirComprobante : EntidadAuditable, IPerteneceAEmpresa
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Empresa propietaria del comprobante compartido.</summary>
    public int EmpresaId { get; set; }

    /// <summary>Comprobante que se puede consultar mediante este enlace.</summary>
    public long ComprobanteId { get; set; }

    /// <summary>Hash SHA-256 hexadecimal del token público; el token en claro nunca se guarda.</summary>
    public string HashToken { get; set; } = null!;

    /// <summary>Vencimiento en UTC.</summary>
    public DateTime ExpiraEl { get; set; }

    /// <summary>Cuándo se revocó, si aplica.</summary>
    public DateTime? RevocadoEl { get; set; }

    /// <summary>Usuario que revocó el enlace, si aplica.</summary>
    public int? RevocadoPor { get; set; }

    /// <summary>Última vez que el enlace se usó, en UTC.</summary>
    public DateTime? UltimoAccesoEl { get; set; }

    /// <summary>Cantidad de consultas válidas del enlace.</summary>
    public int Accesos { get; set; }

    /// <summary>Comprobante asociado.</summary>
    public Comprobante Comprobante { get; set; } = null!;
}