using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Trazabilidad;

namespace InvoiceSystemPE.Application.Trazabilidad;

/// <summary>Filtros de la consulta de auditoría tal como llegan de la API (identificadores públicos).</summary>
/// <param name="CuentaId">Cuenta (solo plataforma).</param>
/// <param name="EmpresaId">Empresa (solo plataforma; en la consulta de una empresa se usa siempre la empresa activa).</param>
/// <param name="UsuarioId">Usuario que actuó.</param>
/// <param name="Accion">Inicio del código de acción, por ejemplo <c>comprobante.</c>.</param>
/// <param name="Resultado">exito, denegado o fallido.</param>
/// <param name="Desde">Desde (UTC). Por defecto, hace 7 días.</param>
/// <param name="Hasta">Hasta (UTC). Por defecto, ahora.</param>
/// <param name="Correlacion">Identificador de seguimiento.</param>
/// <param name="NumeroPagina">Página, desde 1.</param>
/// <param name="Tamano">Registros por página, entre 1 y 100.</param>
public sealed record ConsultaAuditoria(Guid? CuentaId, Guid? EmpresaId, Guid? UsuarioId, string Accion, string Resultado, DateTime? Desde, DateTime? Hasta, string Correlacion, int NumeroPagina = 1, int Tamano = 50);

/// <summary>Filtros de la consulta de eventos técnicos.</summary>
/// <param name="Origen">api, worker o navegador.</param>
/// <param name="Tipo">Tipo de evento.</param>
/// <param name="Desde">Desde (UTC). Por defecto, hace 7 días.</param>
/// <param name="Hasta">Hasta (UTC). Por defecto, ahora.</param>
/// <param name="Correlacion">Identificador de seguimiento.</param>
/// <param name="NumeroPagina">Página, desde 1.</param>
/// <param name="Tamano">Registros por página, entre 1 y 100.</param>
public sealed record ConsultaEventosTecnicos(string Origen, string Tipo, DateTime? Desde, DateTime? Hasta, string Correlacion, int NumeroPagina = 1, int Tamano = 50);

/// <summary>Evento técnico tal como lo ve el personal de la plataforma (sin el identificador interno).</summary>
/// <param name="Fecha">Fecha (UTC).</param>
/// <param name="Origen">api, worker o navegador.</param>
/// <param name="Tipo">Tipo de evento.</param>
/// <param name="Ruta">Plantilla de la ruta, pantalla o trabajo.</param>
/// <param name="Metodo">Método HTTP o clase de error del navegador.</param>
/// <param name="Codigo">Estado HTTP, si aplica.</param>
/// <param name="DuracionMs">Duración, si aplica.</param>
/// <param name="Mensaje">Tipo de error o mensaje depurado.</param>
/// <param name="Detalle">Pila depurada del navegador, si la hay.</param>
/// <param name="Correlacion">Código de seguimiento.</param>
/// <param name="UsuarioIdPublico">Usuario del token, si había sesión.</param>
/// <param name="EmpresaIdPublico">Empresa activa del token, si la había.</param>
public sealed record EventoTecnicoDetalle(DateTime Fecha, string Origen, string Tipo, string Ruta, string Metodo, int? Codigo, int? DuracionMs, string Mensaje, string Detalle, string Correlacion, Guid? UsuarioIdPublico, Guid? EmpresaIdPublico);

/// <summary>Consulta administrativa de la auditoría y de los eventos técnicos. Toda consulta queda auditada.</summary>
public interface IConsultaAuditoriaService
{
    /// <summary>Auditoría de toda la plataforma (personal con permiso de plataforma y MFA).</summary>
    /// <param name="consulta">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>> ListarPlataformaAsync(ConsultaAuditoria consulta, CancellationToken cancellationToken = default);

    /// <summary>Auditoría de la empresa activa (administradores de la empresa); nunca ve otras empresas.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="consulta">Filtros (se ignoran cuenta y empresa).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>> ListarEmpresaAsync(int empresaId, ConsultaAuditoria consulta, CancellationToken cancellationToken = default);

    /// <summary>Eventos técnicos de la plataforma.</summary>
    /// <param name="consulta">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<ApiResponse<PaginaConsulta<EventoTecnicoDetalle>>> ListarEventosAsync(ConsultaEventosTecnicos consulta, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ConsultaAuditoriaService(IRepositorioConsultaAuditoria repositorio, IRegistroAuditoria auditoria, TimeProvider reloj) : IConsultaAuditoriaService
{
    /// <summary>Rango máximo de una consulta, para no recorrer la tabla completa.</summary>
    public const int DiasMaximos = 93;

    private const string CampoFechas = "desde";
    private const string CampoPagina = "numeroPagina";

    /// <inheritdoc />
    public async Task<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>> ListarPlataformaAsync(ConsultaAuditoria consulta, CancellationToken cancellationToken = default)
    {
        var errores = ValidarComunes(consulta.Accion, consulta.Resultado, consulta.Correlacion, consulta.NumeroPagina, consulta.Tamano);
        var (desde, hasta) = Rango(consulta.Desde, consulta.Hasta, errores);
        if (errores.Count > 0)
        {
            return ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>.Invalid(errores);
        }

        int? cuentaId = null;
        int? empresaId = null;
        int? usuarioId = null;
        if (consulta.CuentaId is { } cuenta)
        {
            cuentaId = await repositorio.CuentaIdAsync(cuenta, cancellationToken) ?? -1;
        }

        if (consulta.EmpresaId is { } empresa)
        {
            empresaId = await repositorio.EmpresaIdAsync(empresa, cancellationToken) ?? -1;
        }

        if (consulta.UsuarioId is { } usuario)
        {
            usuarioId = await repositorio.UsuarioIdAsync(usuario, cancellationToken) ?? -1;
        }

        var filtro = new FiltroAuditoria(cuentaId, empresaId, usuarioId, Limpiar(consulta.Accion), Limpiar(consulta.Resultado), desde, hasta, Limpiar(consulta.Correlacion), consulta.NumeroPagina, consulta.Tamano);
        var pagina = await repositorio.ListarAuditoriaAsync(filtro, cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.AuditoriaConsultada, null, nameof(Auditoria), null, ResumenFiltros(consulta, desde, hasta), cancellationToken);

        return ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>.Ok(pagina, AppResponseMessages.EndpointOperations.PlataformaAuditoriaAuditoria, AppResponseCodes.Messages.EndpointOperations.PlataformaAuditoriaAuditoria);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>> ListarEmpresaAsync(int empresaId, ConsultaAuditoria consulta, CancellationToken cancellationToken = default)
    {
        var errores = ValidarComunes(consulta.Accion, consulta.Resultado, consulta.Correlacion, consulta.NumeroPagina, consulta.Tamano);
        var (desde, hasta) = Rango(consulta.Desde, consulta.Hasta, errores);
        if (errores.Count > 0)
        {
            return ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>.Invalid(errores);
        }

        int? usuarioId = null;
        if (consulta.UsuarioId is { } usuario)
        {
            usuarioId = await repositorio.UsuarioIdAsync(usuario, cancellationToken) ?? -1;
        }

        // La empresa sale siempre del token: aunque el cliente envíe otra cuenta o empresa, se ignoran.
        var filtro = new FiltroAuditoria(null, empresaId, usuarioId, Limpiar(consulta.Accion), Limpiar(consulta.Resultado), desde, hasta, Limpiar(consulta.Correlacion), consulta.NumeroPagina, consulta.Tamano);
        var pagina = await repositorio.ListarAuditoriaAsync(filtro, cancellationToken);
        var sinIp = pagina.Items.Select(r => r with { Ip = null }).ToList();
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.AuditoriaEmpresaConsultada, empresaId, nameof(Auditoria), null, ResumenFiltros(consulta with { CuentaId = null, EmpresaId = null }, desde, hasta), cancellationToken);

        return ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>.Ok(pagina with { Items = sinIp }, AppResponseMessages.EndpointOperations.AuditoriaEmpresaListar, AppResponseCodes.Messages.EndpointOperations.AuditoriaEmpresaListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PaginaConsulta<EventoTecnicoDetalle>>> ListarEventosAsync(ConsultaEventosTecnicos consulta, CancellationToken cancellationToken = default)
    {
        var errores = ValidarComunes(null, null, consulta.Correlacion, consulta.NumeroPagina, consulta.Tamano);
        if (Limpiar(consulta.Origen) is { } origen && !EventosTecnicos.Origenes.Contains(origen))
        {
            errores.SetError("origen", AppResponseMessages.ValidationDetails.ChooseOrigin(string.Join(", ", EventosTecnicos.Origenes)), AppResponseCodes.Messages.ValidationDetails.ChooseOrigin);
        }

        if (Limpiar(consulta.Tipo) is { } tipo && !EventosTecnicos.Tipos.Contains(tipo))
        {
            errores.SetError("tipo", AppResponseMessages.ValidationDetails.ChooseType(string.Join(", ", EventosTecnicos.Tipos)), AppResponseCodes.Messages.ValidationDetails.ChooseType);
        }

        var (desde, hasta) = Rango(consulta.Desde, consulta.Hasta, errores);
        if (errores.Count > 0)
        {
            return ApiResponse<PaginaConsulta<EventoTecnicoDetalle>>.Invalid(errores);
        }

        var filtro = new FiltroEventosTecnicos(Limpiar(consulta.Origen), Limpiar(consulta.Tipo), desde, hasta, Limpiar(consulta.Correlacion), consulta.NumeroPagina, consulta.Tamano);
        var pagina = await repositorio.ListarEventosAsync(filtro, cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.EventosTecnicosConsultados, null, nameof(EventoTecnico), null,
            new { consulta.Origen, consulta.Tipo, desde, hasta, consulta.Correlacion, consulta.NumeroPagina, consulta.Tamano }, cancellationToken);

        var items = pagina.Items.Select(e => new EventoTecnicoDetalle(e.Fecha, e.Origen, e.Tipo, e.Ruta, e.Metodo, e.Codigo, e.DuracionMs, e.Mensaje, e.Detalle, e.Correlacion, e.UsuarioIdPublico, e.EmpresaIdPublico)).ToList();
        return ApiResponse<PaginaConsulta<EventoTecnicoDetalle>>.Ok(new PaginaConsulta<EventoTecnicoDetalle>(items, pagina.NumeroPagina, pagina.Tamano, pagina.HaySiguiente), AppResponseMessages.EndpointOperations.PlataformaAuditoriaEventosTecnicos, AppResponseCodes.Messages.EndpointOperations.PlataformaAuditoriaEventosTecnicos);
    }

    /// <summary>
    /// Valida los filtros comunes.
    /// </summary>
    /// <param name="accion">Prefijo de acción.</param>
    /// <param name="resultado">Resultado.</param>
    /// <param name="correlacion">Seguimiento.</param>
    /// <param name="numeroPagina">Página.</param>
    /// <param name="tamano">Tamaño de página.</param>
    /// <returns>Errores por campo.</returns>
#pragma warning disable S3776
    private static ValidationErrors ValidarComunes(string accion, string resultado, string correlacion, int numeroPagina, int tamano)
#pragma warning restore S3776
    {
        var errores = new ValidationErrors();
        if (Limpiar(accion) is { } a && (a.Length > 80 || !a.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '-')))
        {
            errores.SetError("accion", AppResponseMessages.BusinessErrors.Validation133, AppResponseCodes.Messages.BusinessErrors.Validation133);
        }

        if (Limpiar(resultado) is { } r && !ResultadosAuditoria.Todos.Contains(r))
        {
            errores.SetError("resultado", AppResponseMessages.ValidationDetails.ChooseResult(string.Join(", ", ResultadosAuditoria.Todos)), AppResponseCodes.Messages.ValidationDetails.ChooseResult);
        }

        if (Limpiar(correlacion) is { } c2 && (c2.Length > 64 || !c2.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or ':' or '.' or '|')))
        {
            errores.SetError("correlacion", AppResponseMessages.BusinessErrors.Validation134, AppResponseCodes.Messages.BusinessErrors.Validation134);
        }

        if (numeroPagina < 1 || numeroPagina > 10_000)
        {
            errores.SetError(CampoPagina, AppResponseMessages.BusinessErrors.Validation135, AppResponseCodes.Messages.BusinessErrors.Validation135);
        }

        if (tamano is < 1 or > 100)
        {
            errores.SetError("tamano", AppResponseMessages.BusinessErrors.Validation136, AppResponseCodes.Messages.BusinessErrors.Validation136);
        }

        return errores;
    }

    /// <summary>
    /// Rango de fechas: por defecto los últimos 7 días; como máximo <see cref="DiasMaximos"/> días.
    /// </summary>
    /// <param name="desde">Desde (UTC) pedido.</param>
    /// <param name="hasta">Hasta (UTC) pedido.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <returns>El rango a consultar.</returns>
    private (DateTime Desde, DateTime Hasta) Rango(DateTime? desde, DateTime? hasta, ValidationErrors errores)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var fin = hasta ?? ahora;
        var inicio = desde ?? fin.AddDays(-7);
        if (inicio >= fin)
        {
            errores.SetError(CampoFechas, AppResponseMessages.BusinessErrors.Validation137, AppResponseCodes.Messages.BusinessErrors.Validation137);
        }
        else if (fin - inicio > TimeSpan.FromDays(DiasMaximos))
        {
            errores.SetError(CampoFechas, AppResponseMessages.Dynamic.MaximumDays(DiasMaximos), AppResponseCodes.Messages.Dynamic.MaximumDays);
        }

        return (inicio, fin);
    }

    /// <summary>
    /// Resumen de los filtros para auditar la consulta.
    /// </summary>
    /// <param name="consulta">Filtros.</param>
    /// <param name="desde">Desde efectivo.</param>
    /// <param name="hasta">Hasta efectivo.</param>
    /// <returns>Objeto con los filtros.</returns>
    private static object ResumenFiltros(ConsultaAuditoria consulta, DateTime desde, DateTime hasta)
    {
        return new { consulta.CuentaId, consulta.EmpresaId, consulta.UsuarioId, consulta.Accion, consulta.Resultado, desde, hasta, consulta.Correlacion, consulta.NumeroPagina, consulta.Tamano };
    }

    /// <summary>
    /// Quita espacios; vacío pasa a null.
    /// </summary>
    /// <param name="texto">Texto.</param>
    /// <returns>El texto limpio o null.</returns>
    private static string Limpiar(string texto)
    {
        return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}