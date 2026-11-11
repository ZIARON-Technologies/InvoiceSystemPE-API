using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Acceso de un usuario a una empresa, con su rol.</summary>
public class EmpresaUsuario : EntidadAuditable, IPerteneceAEmpresa
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public int UsuarioId { get; set; }
    public RolEmpresa Rol { get; set; }
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}