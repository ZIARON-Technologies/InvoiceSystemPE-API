using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Empresa emisora (RUC) que pertenece a una cuenta.</summary>
public class EmpresaEntity : AuditableEntity
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int CuentaId { get; set; }
    public string Ruc { get; set; } = null!;
    public string RazonSocial { get; set; } = null!;
    public string? NombreComercial { get; set; }

    // Domicilio fiscal
    public string Direccion { get; set; } = null!;
    public string? Urbanizacion { get; set; }
    public string Departamento { get; set; } = null!;
    public string Provincia { get; set; } = null!;
    public string Distrito { get; set; } = null!;
    public string Ubigeo { get; set; } = null!;
    /// <summary>Código de establecimiento anexo; "0000" es el domicilio fiscal.</summary>
    public string CodigoEstablecimiento { get; set; } = "0000";

    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public string? SitioWeb { get; set; }
    public string? LogoRuta { get; set; }

    public AmbienteSunat Ambiente { get; set; } = AmbienteSunat.Beta;
    public ModoEnvio ModoEnvio { get; set; } = ModoEnvio.Sunat;
    public FormatoImpresion FormatoImpresion { get; set; } = FormatoImpresion.A4;
    public bool ConfiguracionCompleta { get; set; }
    public bool Activo { get; set; } = true;

    public CuentaEntity Cuenta { get; set; } = null!;
    public EmpresaCredencialEntity? Credencial { get; set; }
    public ICollection<EmpresaUsuarioEntity> Usuarios { get; set; } = [];
    public ICollection<SerieEntity> Series { get; set; } = [];
}
