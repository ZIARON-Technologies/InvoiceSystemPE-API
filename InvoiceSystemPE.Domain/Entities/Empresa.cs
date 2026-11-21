using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Empresa emisora (RUC) que pertenece a una cuenta.
/// </summary>
public class Empresa : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CuentaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ruc { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RazonSocial { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string NombreComercial { get; set; }

    // Domicilio fiscal
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Direccion { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Urbanizacion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Departamento { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Provincia { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Distrito { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ubigeo { get; set; } = null!;

    /// <summary>
    /// Código de establecimiento anexo; "0000" es el domicilio fiscal.
    /// </summary>
    public string CodigoEstablecimiento { get; set; } = "0000";

    /// <summary>
    /// Cuenta de detracciones en el Banco de la Nación (se propone al emitir una factura con detracción).
    /// </summary>
    public string CuentaDetracciones { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Correo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Telefono { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SitioWeb { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string LogoRuta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AmbienteSunat Ambiente { get; set; } = AmbienteSunat.Beta;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ModoEnvio ModoEnvio { get; set; } = ModoEnvio.Sunat;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public FormatoImpresion FormatoImpresion { get; set; } = FormatoImpresion.A4;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool ConfiguracionCompleta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Cuenta Cuenta { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public EmpresaCredencial Credencial { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<EmpresaUsuario> Usuarios { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Serie> Series { get; set; } = [];
}