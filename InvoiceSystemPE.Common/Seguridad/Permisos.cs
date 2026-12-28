namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>
/// Un permiso: código (el que viaja en el token) y texto para la pantalla de perfiles.
/// </summary>
public sealed record Permiso(string Codigo, string Nombre, string Descripcion);

/// <summary>
/// Permisos agrupados por módulo del menú, en el orden en que se muestran.
/// </summary>
public sealed record ModuloPermisos(string Nombre, IReadOnlyList<Permiso> Permisos);

/// <summary>
/// Permisos del sistema. Los perfiles (tabla <c>Perfil</c>) se arman con estos códigos; el perfil marcado
/// como administrador los tiene todos, incluidos los que se agreguen después.
/// Para agregar uno: constante aquí, en <see cref="Modulos"/> y, si corresponde, en los perfiles predefinidos.
/// </summary>
public static class Permisos
{

    /// <summary>
    /// Define el valor constante ComprobantesVer.
    /// </summary>
    public const string ComprobantesVer = "comprobantes.ver";

    /// <summary>
    /// Define el valor constante ComprobantesEmitir.
    /// </summary>
    public const string ComprobantesEmitir = "comprobantes.emitir";

    /// <summary>
    /// Define el valor constante ComprobantesAnular.
    /// </summary>
    public const string ComprobantesAnular = "comprobantes.anular";

    /// <summary>Emitir notas de crédito y débito.</summary>
    public const string NotasEmitir = "notas.emitir";

    /// <summary>Consultar guías de remisión.</summary>
    public const string GuiasVer = "guias.ver";

    /// <summary>Emitir guías de remisión.</summary>
    public const string GuiasEmitir = "guias.emitir";

    /// <summary>
    /// Define el valor constante ClientesVer.
    /// </summary>
    public const string ClientesVer = "clientes.ver";

    /// <summary>
    /// Define el valor constante ClientesEditar.
    /// </summary>
    public const string ClientesEditar = "clientes.editar";

    /// <summary>
    /// Define el valor constante ProductosVer.
    /// </summary>
    public const string ProductosVer = "productos.ver";

    /// <summary>
    /// Define el valor constante ProductosEditar.
    /// </summary>
    public const string ProductosEditar = "productos.editar";

    /// <summary>
    /// Define el valor constante ReportesVer.
    /// </summary>
    public const string ReportesVer = "reportes.ver";

    /// <summary>
    /// Define el valor constante EmpresaEditar.
    /// </summary>
    public const string EmpresaEditar = "empresa.editar";

    /// <summary>Certificado digital y usuario SOL de la empresa.</summary>
    public const string EmpresaCredenciales = "empresa.credenciales";

    /// <summary>API keys y webhooks.</summary>
    public const string IntegracionesAdministrar = "integraciones.administrar";

    /// <summary>
    /// Define el valor constante SeguridadAdministrar.
    /// </summary>
    public const string SeguridadAdministrar = "seguridad.administrar";

    /// <summary>Consultar la actividad (auditoría) de la empresa.</summary>
    public const string AuditoriaVer = "auditoria.ver";

    /// <summary>
    /// Almacena el estado asociado a Modulos.
    /// </summary>
    public static readonly IReadOnlyList<ModuloPermisos> Modulos =
    [
        new("Ventas",
        [
            new(ComprobantesVer, "Ver comprobantes", "Consultar facturas, boletas, notas y su estado en SUNAT, y descargar sus archivos."),
            new(ComprobantesEmitir, "Emitir facturas y boletas", "Emitir facturas y boletas, reenviarlas a SUNAT y enviarlas por correo."),
            new(NotasEmitir, "Emitir notas de crédito y débito", "Corregir comprobantes con notas de crédito o débito (descuentos, devoluciones, intereses)."),
            new(ComprobantesAnular, "Anular comprobantes", "Dar de baja comprobantes, ver resúmenes y bajas, y emitir notas de crédito que anulan una venta.")
        ]),
        new("Guías de remisión",
        [
            new(GuiasVer, "Ver guías", "Consultar las guías de remisión y descargar sus archivos."),
            new(GuiasEmitir, "Emitir guías", "Emitir guías de remisión para trasladar mercadería.")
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
            new(EmpresaEditar, "Editar la empresa", "Datos y logo de la empresa, series y configuración inicial."),
            new(EmpresaCredenciales, "Certificado digital y usuario SOL", "Subir o cambiar el certificado digital y el usuario SOL con los que se firma y envía a SUNAT."),
            new(IntegracionesAdministrar, "Integraciones", "Crear y revocar API keys y configurar webhooks para conectar otros sistemas.")
        ]),
        new("Seguridad",
        [
            new(SeguridadAdministrar, "Administrar usuarios y perfiles", "Dar acceso a otras personas y definir qué puede hacer cada perfil."),
            new(AuditoriaVer, "Ver la actividad", "Consultar quién hizo qué en la empresa (auditoría).")
        ])
    ];

    /// <summary>
    /// Todos los códigos, en orden.
    /// </summary>
    public static readonly IReadOnlyList<string> Todos = [.. Modulos.SelectMany(m => m.Permisos).Select(p => p.Codigo)];

    /// <summary>
    /// Perfiles con los que nace cada cuenta. El administrador tiene todos los permisos.
    /// </summary>
    public static readonly IReadOnlyList<PerfilPredefinido> Predefinidos =
    [
        new("Administrador", "Acceso total, incluida la seguridad y los datos de la empresa.", true, []),
        new(PerfilVendedor, "Atiende y emite facturas y boletas; registra clientes y consulta productos.", false,
            [ComprobantesVer, ComprobantesEmitir, ClientesVer, ClientesEditar, ProductosVer]),
        new("Supervisor", "Lo del vendedor, más notas, anulaciones, guías, productos y reportes.", false,
            [ComprobantesVer, ComprobantesEmitir, NotasEmitir, ComprobantesAnular, GuiasVer, GuiasEmitir,
                ClientesVer, ClientesEditar, ProductosVer, ProductosEditar, ReportesVer]),
        new("Contador", "Consulta comprobantes, guías, reportes y la actividad, y descarga sus archivos; no emite.", false,
            [ComprobantesVer, GuiasVer, ClientesVer, ProductosVer, ReportesVer, AuditoriaVer]),
        new("Solo lectura", "Consulta comprobantes, guías, clientes, productos y reportes, sin modificar nada.", false,
            [ComprobantesVer, GuiasVer, ClientesVer, ProductosVer, ReportesVer])
    ];

    /// <summary>Nombre del perfil predefinido de quien atiende (antes "Emisor").</summary>
    public const string PerfilVendedor = "Vendedor";

    /// <summary>Nombre anterior del perfil <see cref="PerfilVendedor"/>.</summary>
    public const string PerfilVendedorAnterior = "Emisor";

    /// <summary>
    /// Permisos nuevos que recibe un perfil existente según los que ya tenía, para que nadie pierda acceso al separar
    /// los permisos (27/12/2026): quien emitía comprobantes ahora necesita también notas y guías, etc.
    /// </summary>
    public static readonly IReadOnlyList<(string Tenia, string Recibe)> Equivalencias =
    [
        (ComprobantesEmitir, NotasEmitir),
        (ComprobantesEmitir, GuiasEmitir),
        (ComprobantesVer, GuiasVer),
        (EmpresaEditar, EmpresaCredenciales),
        (EmpresaEditar, IntegracionesAdministrar),
        (SeguridadAdministrar, AuditoriaVer)
    ];

    /// <summary>
    /// Define el valor constante PerfilAdministrador.
    /// </summary>
    public const string PerfilAdministrador = "Administrador";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool Existe(string codigo)
    {
        return Todos.Contains(codigo, StringComparer.Ordinal);
    }
}

/// <summary>
/// Perfil con el que nace cada cuenta.
/// </summary>
public sealed record PerfilPredefinido(string Nombre, string Descripcion, bool EsAdministrador, IReadOnlyList<string> Permisos);