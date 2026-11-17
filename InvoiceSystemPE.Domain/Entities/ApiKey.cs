using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Clave de acceso a la API pública. Solo se guarda su hash.</summary>
public class ApiKey : EntidadAuditable
{
    public int Id { get; set; }
    /// <summary>Identificador seguro para la API; nunca se expone la clave interna.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();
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

    public Cuenta Cuenta { get; set; } = null!;
    public Empresa Empresa { get; set; }
}