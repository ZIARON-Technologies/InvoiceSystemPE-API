namespace InvoiceSystemPE.Domain.Trazabilidad;

/// <summary>Filtros de la consulta de auditoría (los identificadores ya resueltos a internos).</summary>
/// <param name="CuentaId">Cuenta (opcional).</param>
/// <param name="EmpresaId">Empresa (opcional; obligatoria en la consulta de una empresa).</param>
/// <param name="UsuarioId">Usuario (opcional).</param>
/// <param name="AccionPrefijo">Inicio del código de acción (opcional), por ejemplo <c>comprobante.</c>.</param>
/// <param name="Resultado">Resultado (opcional).</param>
/// <param name="Desde">Desde (UTC, inclusive).</param>
/// <param name="Hasta">Hasta (UTC, exclusivo).</param>
/// <param name="Correlacion">Identificador de seguimiento (opcional).</param>
/// <param name="NumeroPagina">Página, desde 1.</param>
/// <param name="Tamano">Registros por página.</param>
public sealed record FiltroAuditoria(int? CuentaId, int? EmpresaId, int? UsuarioId, string AccionPrefijo, string Resultado, DateTime Desde, DateTime Hasta, string Correlacion, int NumeroPagina, int Tamano);

/// <summary>Registro de auditoría para la consulta administrativa.</summary>
/// <param name="Fecha">Fecha y hora UTC.</param>
/// <param name="Accion">Código de la acción.</param>
/// <param name="Resultado">Resultado.</param>
/// <param name="Entidad">Tipo de lo afectado.</param>
/// <param name="EntidadId">Identificador de lo afectado.</param>
/// <param name="Detalle">Detalle (JSON) sin secretos.</param>
/// <param name="Ip">IP del cliente.</param>
/// <param name="Correlacion">Identificador de seguimiento.</param>
/// <param name="UsuarioIdPublico">Usuario que actuó.</param>
/// <param name="UsuarioCorreo">Correo del usuario que actuó.</param>
/// <param name="EmpresaIdPublico">Empresa afectada.</param>
/// <param name="EmpresaRuc">RUC de la empresa afectada.</param>
/// <param name="CuentaIdPublico">Cuenta afectada.</param>
public sealed record RegistroAuditoriaConsulta(DateTime Fecha, string Accion, string Resultado, string Entidad, string EntidadId, string Detalle, string Ip, string Correlacion,
    Guid? UsuarioIdPublico, string UsuarioCorreo, Guid? EmpresaIdPublico, string EmpresaRuc, Guid? CuentaIdPublico);

/// <summary>Filtros de la consulta de eventos técnicos.</summary>
/// <param name="Origen">Origen (opcional).</param>
/// <param name="Tipo">Tipo (opcional).</param>
/// <param name="Desde">Desde (UTC, inclusive).</param>
/// <param name="Hasta">Hasta (UTC, exclusivo).</param>
/// <param name="Correlacion">Identificador de seguimiento (opcional).</param>
/// <param name="NumeroPagina">Página, desde 1.</param>
/// <param name="Tamano">Registros por página.</param>
public sealed record FiltroEventosTecnicos(string Origen, string Tipo, DateTime Desde, DateTime Hasta, string Correlacion, int NumeroPagina, int Tamano);

/// <summary>Página de una consulta sin contar el total (evita recorrer tablas grandes): indica si hay una página siguiente.</summary>
/// <typeparam name="T">Tipo de los registros.</typeparam>
/// <param name="Items">Registros de la página.</param>
/// <param name="NumeroPagina">Página.</param>
/// <param name="Tamano">Registros por página.</param>
/// <param name="HaySiguiente">Hay más registros después de esta página.</param>
public sealed record PaginaConsulta<T>(IReadOnlyList<T> Items, int NumeroPagina, int Tamano, bool HaySiguiente);