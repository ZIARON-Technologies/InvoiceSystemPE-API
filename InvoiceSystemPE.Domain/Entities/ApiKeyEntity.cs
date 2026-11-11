using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Clave de acceso a la API pública. Solo se guarda su hash.</summary>
public class ApiKeyEntity : AuditableEntity
{
    public int Id { get; set; }
    public int CuentaId { get; set; }
    /// <summary>null = sirve para todas las empresas de la cuenta.</summary>
    public int? EmpresaId { get; set; }
    public string Nombre { get; set; } = null!;
    /// <summary>Parte visible que permite identificarla.</summary>
    public string Prefijo { get; set; } = null!;
    public string HashClave { get; set; } = null!;
    public AmbienteApiKey Ambiente { get; set; } = AmbienteApiKey.Prueba;
    public DateTime? Expira { get; set; }
    public DateTime? UltimoUso { get; set; }
    public bool Revocada { get; set; }

    public CuentaEntity Cuenta { get; set; } = null!;
    public EmpresaEntity? Empresa { get; set; }
}
