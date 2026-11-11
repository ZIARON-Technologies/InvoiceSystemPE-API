using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cliente (receptor) registrado por una empresa.</summary>
public class ClienteEntity : AuditableEntity, IPerteneceAEmpresa
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int EmpresaId { get; set; }
    /// <summary>Catálogo 06: 1 DNI, 6 RUC, 0 sin documento…</summary>
    public string TipoDocumentoIdentidad { get; set; } = null!;
    public string NumeroDocumento { get; set; } = null!;
    /// <summary>Razón social o nombres y apellidos.</summary>
    public string Nombre { get; set; } = null!;
    public string? Direccion { get; set; }
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public bool Activo { get; set; } = true;

    public EmpresaEntity Empresa { get; set; } = null!;
}
