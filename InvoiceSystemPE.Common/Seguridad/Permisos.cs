namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>Un permiso: código (el que viaja en el token) y texto para la pantalla de perfiles.</summary>
public sealed record Permiso(string Codigo, string Nombre, string Descripcion);

/// <summary>Permisos agrupados por módulo del menú, en el orden en que se muestran.</summary>
public sealed record ModuloPermisos(string Nombre, IReadOnlyList<Permiso> Permisos);

/// <summary>
/// Permisos del sistema. Los perfiles (tabla <c>Perfil</c>) se arman con estos códigos; el perfil marcado
/// como administrador los tiene todos, incluidos los que se agreguen después.
/// Para agregar uno: constante aquí, en <see cref="Modulos"/> y, si corresponde, en los perfiles predefinidos.
/// </summary>
public static class Permisos
{
    public const string ComprobantesVer = "comprobantes.ver";
    public const string ComprobantesEmitir = "comprobantes.emitir";
    public const string ComprobantesAnular = "comprobantes.anular";
    public const string ClientesVer = "clientes.ver";
    public const string ClientesEditar = "clientes.editar";
    public const string ProductosVer = "productos.ver";
    public const string ProductosEditar = "productos.editar";
    public const string ReportesVer = "reportes.ver";
    public const string EmpresaEditar = "empresa.editar";
    public const string SeguridadAdministrar = "seguridad.administrar";

    public static readonly IReadOnlyList<ModuloPermisos> Modulos =
    [
        new("Ventas",
        [
            new(ComprobantesVer, "Ver comprobantes", "Consultar facturas, boletas, notas y su estado en SUNAT."),
            new(ComprobantesEmitir, "Emitir comprobantes", "Emitir facturas, boletas y notas."),
            new(ComprobantesAnular, "Anular comprobantes", "Dar de baja comprobantes y emitir notas de crédito por anulación.")
        ]),
        new("Catálogos",
        [
            new(ClientesVer, "Ver clientes", "Consultar la lista de clientes."),
            new(ClientesEditar, "Registrar y editar clientes", "Agregar, modificar y desactivar clientes."),
            new(ProductosVer, "Ver productos", "Consultar la lista de productos y servicios."),
            new(ProductosEditar, "Registrar y editar productos", "Agregar, modificar y desactivar productos.")
        ]),
        new("Reportes",
        [
            new(ReportesVer, "Ver reportes", "Ventas por período y registro de ventas.")
        ]),
        new("Configuración",
        [
            new(EmpresaEditar, "Editar la empresa", "Datos de la empresa, series, certificado digital y usuario SOL.")
        ]),
        new("Seguridad",
        [
            new(SeguridadAdministrar, "Administrar usuarios y perfiles", "Dar acceso a otras personas y definir qué puede hacer cada perfil.")
        ])
    ];

    /// <summary>Todos los códigos, en orden.</summary>
    public static readonly IReadOnlyList<string> Todos = [.. Modulos.SelectMany(m => m.Permisos).Select(p => p.Codigo)];

    public static bool Existe(string codigo) => Todos.Contains(codigo, StringComparer.Ordinal);

    /// <summary>Perfiles con los que nace cada cuenta. El administrador tiene todos los permisos.</summary>
    public static readonly IReadOnlyList<PerfilPredefinido> Predefinidos =
    [
        new("Administrador", "Acceso total, incluida la seguridad y los datos de la empresa.", true, []),
        new("Emisor", "Emite comprobantes y registra clientes y productos.", false,
            [ComprobantesVer, ComprobantesEmitir, ClientesVer, ClientesEditar, ProductosVer, ProductosEditar, ReportesVer]),
        new("Solo lectura", "Consulta comprobantes, clientes, productos y reportes, sin modificar nada.", false,
            [ComprobantesVer, ClientesVer, ProductosVer, ReportesVer])
    ];

    public const string PerfilAdministrador = "Administrador";
}

/// <summary>Perfil con el que nace cada cuenta.</summary>
public sealed record PerfilPredefinido(string Nombre, string Descripcion, bool EsAdministrador, IReadOnlyList<string> Permisos);