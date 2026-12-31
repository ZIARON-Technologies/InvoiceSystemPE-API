using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Seguridad;

public sealed record DatosPerfilAcceso(string Nombre, string Descripcion, IReadOnlyList<string> Permisos);

public sealed record PerfilDetalle(
    Guid IdPublico,
    string Nombre,
    string Descripcion,
    bool EsAdministrador,
    bool EsPredefinido,
    IReadOnlyList<string> Permisos,
    int Usuarios);

public sealed record PerfilResumen(Guid IdPublico, string Nombre);

public sealed record UsuarioEmpresa(
    Guid IdPublico,
    string Nombres,
    string ApellidoPaterno,
    string ApellidoMaterno,
    string Correo,
    PerfilResumen Perfil,
    bool Activo,
    DateTime? UltimoAcceso,
    bool DebeCambiarClave,
    bool EsUstedMismo,
    bool PuedeRestablecer = false);

/// <summary>
/// Acceso restablecido por un administrador: contraseña temporal nueva (se muestra una sola vez y se cambia al
/// entrar). Si la persona tenía verificación en dos pasos, quedó desactivada.
/// </summary>
/// <param name="ClaveTemporal">Contraseña temporal.</param>
/// <param name="VerificacionDesactivada">Tenía verificación en dos pasos y se desactivó.</param>
public sealed record AccesoRestablecido(string ClaveTemporal, bool VerificacionDesactivada);

/// <summary>
/// Correo de la persona; nombres y apellidos solo si todavía no tiene cuenta.
/// </summary>
public sealed record DatosNuevoAcceso(string Correo, string Nombres, string ApellidoPaterno, string ApellidoMaterno, Guid PerfilIdPublico);

public sealed record DatosAcceso(Guid PerfilIdPublico, bool Activo);

/// <summary>
/// Usuario agregado. <see cref="ClaveTemporal"/> solo viene si se creó la cuenta: se muestra una sola vez y el
/// usuario debe cambiarla al entrar.
/// </summary>
public sealed record UsuarioAgregado(UsuarioEmpresa Usuario, string ClaveTemporal)
{
    /// <summary>Se le envió una invitación por correo para crear su contraseña (entonces no hay contraseña temporal).</summary>
    public bool InvitacionEnviada { get; init; }
}

/// <summary>
/// Seguridad de la empresa activa: perfiles (de la cuenta dueña de la empresa) y usuarios con acceso.
/// Reglas: nadie cambia ni quita su propio acceso, y la empresa siempre conserva un administrador activo.
/// </summary>
public interface ISeguridadService
{
    /// <summary>Lista los permisos agrupados por módulo.</summary>
    ApiResponse<IReadOnlyList<ModuloPermisos>> ListarPermisos();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<PerfilDetalle>>> PerfilesAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<PerfilDetalle>> CrearPerfilAsync(int empresaId, Guid usuarioActual, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> EliminarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<UsuarioEmpresa>>> UsuariosAsync(int empresaId, Guid usuarioActual, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<UsuarioAgregado>> AgregarUsuarioAsync(int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<UsuarioEmpresa>> ActualizarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, DatosAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> QuitarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restablece el acceso de una persona que perdió su contraseña temporal, su contraseña o su teléfono: genera una
    /// contraseña temporal nueva, desactiva la verificación en dos pasos y cierra sus sesiones. Solo para personas
    /// cuyas cuentas administra esta cuenta (no dueñas de otra cuenta ni con accesos en empresas ajenas); nunca la
    /// propia.
    /// </summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioActual">Quien restablece.</param>
    /// <param name="usuarioIdPublico">Persona a restablecer.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal nueva.</returns>
    Task<ApiResponse<AccesoRestablecido>> RestablecerAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Dependencias inyectadas: repositorios de seguridad, cuentas y suscripciones, avisos, auditoría, invitaciones y reloj.")]
public sealed class SeguridadService(
    IRepositorioSeguridad seguridad,
    IRepositorioEmpresas empresas,
    IRepositorioUsuarios usuarios,
    IRepositorioSeguridadCuenta seguridadCuenta,
    ISuscripcionesService suscripciones,
    IHasherClave hasher,
    IAvisosSeguridad avisos,
    IRegistroAuditoria auditoria,
    IInvitacionesUsuario invitaciones,
    TimeProvider reloj) : ISeguridadService
{
    /// <inheritdoc />
    public ApiResponse<IReadOnlyList<ModuloPermisos>> ListarPermisos()
    {
        return ApiResponse<IReadOnlyList<ModuloPermisos>>.Ok(Permisos.Modulos, AppResponseMessages.EndpointOperations.SeguridadListarPermisos, AppResponseCodes.Messages.EndpointOperations.SeguridadListarPermisos);
    }

    /// <summary>
    /// Define el valor constante EmpresaNoEncontrada.
    /// </summary>
#pragma warning disable S1192
    private const string EmpresaNoEncontrada = AppResponseMessages.ControllerValidation.Message003;
    private const string Nombre = "nombre";
    /// <summary>Mensaje cuando se pierde el permiso de administrar usuarios.</summary>
    private const string MensajeSinPermisoUsuarios = AppResponseMessages.SharedErrors.UserAdministrationDenied;
#pragma warning restore S1192

    // ---------------------------------------------------------------- Perfiles
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<PerfilDetalle>>> PerfilesAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<IReadOnlyList<PerfilDetalle>>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }
        var perfiles = await seguridad.PerfilesAsync(cuentaId, cancellationToken);
        var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);

        return ApiResponse<IReadOnlyList<PerfilDetalle>>.Ok([.. perfiles.Select(p => Mapear(p, usos.GetValueOrDefault(p.Id)))], AppResponseMessages.EndpointOperations.SeguridadListarPerfiles, AppResponseCodes.Messages.EndpointOperations.SeguridadListarPerfiles);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<PerfilDetalle>> CrearPerfilAsync(int empresaId, Guid usuarioActual, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<PerfilDetalle>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<PerfilDetalle>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<PerfilDetalle>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var (nombre, descripcion, permisos, errores) = ValidarPerfil(datos);
            if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre, null, cancellationToken))
            {
                errores.SetError(Nombre, AppResponseMessages.BusinessErrors.Validation068, AppResponseCodes.Messages.BusinessErrors.Validation068);
            }

            if (errores.Count > 0)
            {
                return ApiResponse<PerfilDetalle>.Invalid(errores);
            }

            var perfil = new Perfil
            {
                CuentaId = cuentaId,
                Nombre = nombre,
                Descripcion = descripcion,
                Permisos = [.. permisos.Select(p => new PerfilPermiso { Permiso = p })]
            };
            seguridad.AgregarPerfil(perfil);
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.PerfilCreado, empresaId, nameof(Perfil), perfil.IdPublico.ToString(), new { perfil.Nombre, Permisos = perfil.Permisos.Count }, cancellationToken);

            return ApiResponse<PerfilDetalle>.Ok(Mapear(perfil, 0), AppResponseMessages.EndpointOperations.SeguridadCrearPerfil, AppResponseCodes.Messages.EndpointOperations.SeguridadCrearPerfil);
        }, cancellationToken);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<PerfilDetalle>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<PerfilDetalle>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<PerfilDetalle>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, perfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return ApiResponse<PerfilDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound015, AppResponseCodes.Messages.BusinessErrors.NotFound015);
            }

            if (perfil.EsAdministrador)
            {
                return ApiResponse<PerfilDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden004, AppResponseCodes.Messages.BusinessErrors.Forbidden004);
            }

            var (nombre, descripcion, permisos, errores) = ValidarPerfil(datos);
            if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre, perfil.Id, cancellationToken))
            {
                errores.SetError("nombre", AppResponseMessages.BusinessErrors.Validation068, AppResponseCodes.Messages.BusinessErrors.Validation068);
            }

            if (errores.Count > 0)
            {
                return ApiResponse<PerfilDetalle>.Invalid(errores);
            }

            perfil.Nombre = nombre;
            perfil.Descripcion = descripcion;
            foreach (var sobra in perfil.Permisos.Where(p => !permisos.Contains(p.Permiso)).ToList())
            {
                perfil.Permisos.Remove(sobra);
                seguridad.QuitarPermiso(sobra);
            }

            foreach (var falta in permisos.Where(p => perfil.Permisos.All(x => x.Permiso != p)))
            {
                perfil.Permisos.Add(new PerfilPermiso { Permiso = falta });
            }

            await seguridad.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.PerfilActualizado, empresaId, nameof(Perfil), perfil.IdPublico.ToString(), new { perfil.Nombre, Permisos = perfil.Permisos.Count }, cancellationToken);
            var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);

            return ApiResponse<PerfilDetalle>.Ok(Mapear(perfil, usos.GetValueOrDefault(perfil.Id)), AppResponseMessages.EndpointOperations.SeguridadActualizarPerfil, AppResponseCodes.Messages.EndpointOperations.SeguridadActualizarPerfil);
        }, cancellationToken);
    }

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> EliminarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<bool>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<bool>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, perfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound015, AppResponseCodes.Messages.BusinessErrors.NotFound015);
            }

            if (perfil.EsAdministrador)
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden005, AppResponseCodes.Messages.BusinessErrors.Forbidden005);
            }

            var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);
            if (usos.GetValueOrDefault(perfil.Id) > 0)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict026, AppResponseCodes.Messages.BusinessErrors.Conflict026);
            }

            if (await seguridad.TieneAccesosHistoricosAsync(perfil.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict027, AppResponseCodes.Messages.BusinessErrors.Conflict027);
            }

            seguridad.QuitarPerfil(perfil);
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.PerfilEliminado, empresaId, nameof(Perfil), perfil.IdPublico.ToString(), new { perfil.Nombre }, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- Usuarios de la empresa
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<UsuarioEmpresa>>> UsuariosAsync(int empresaId, Guid usuarioActual, CancellationToken cancellationToken = default)
    {
        var accesos = await seguridad.AccesosAsync(empresaId, cancellationToken);
        var administrables = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is { } cuentaId
            ? await seguridad.AdministrablesAsync(cuentaId, [.. accesos.Select(a => a.UsuarioId)], cancellationToken)
            : [];

        return ApiResponse<IReadOnlyList<UsuarioEmpresa>>.Ok([.. accesos.Select(a => Mapear(a, usuarioActual, administrables.Contains(a.UsuarioId)))], AppResponseMessages.EndpointOperations.SeguridadListarUsuarios, AppResponseCodes.Messages.EndpointOperations.SeguridadListarUsuarios);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<UsuarioAgregado>> AgregarUsuarioAsync(int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<UsuarioAgregado>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, () => AgregarUsuarioEnCuentaAsync(cuentaId, empresaId, usuarioActual, datos, cancellationToken), cancellationToken);
    }

    /// <summary>Valida el cupo y registra el acceso dentro del bloqueo de la cuenta.</summary>
#pragma warning disable S3776
    private async Task<ApiResponse<UsuarioAgregado>> AgregarUsuarioEnCuentaAsync(int cuentaId, int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
        {
            return ApiResponse<UsuarioAgregado>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
        {
            return ApiResponse<UsuarioAgregado>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
        }

        var correo = ReglasCuenta.NormalizarCorreo(datos.Correo);
        if (!ReglasCuenta.EsCorreoValido(correo))
        {
            return ApiResponse<UsuarioAgregado>.Invalid("correo", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var perfil = await seguridad.PerfilAsync(cuentaId, datos.PerfilIdPublico, cancellationToken);
        if (perfil is null)
        {
            return ApiResponse<UsuarioAgregado>.Invalid("perfil", AppResponseMessages.BusinessErrors.Validation069, AppResponseCodes.Messages.BusinessErrors.Validation069);
        }

        string claveTemporal = null;
        string tokenInvitacion = null;
        var usuario = await usuarios.ObtenerPorCorreoAsync(correo, cancellationToken);
        var esNuevo = usuario is null;
        if (usuario is null)
        {
            // Todavía no tiene cuenta. Con correo disponible recibe una invitación para crear su propia contraseña
            // (nadie más la conoce); sin correo, se crea con una contraseña temporal que debe cambiar al entrar.
            var nombres = TextHelper.Clean(datos.Nombres);
            var apellidoPaterno = TextHelper.Clean(datos.ApellidoPaterno);
            var apellidoMaterno = TextHelper.Clean(datos.ApellidoMaterno);
            var errores = new ValidationErrors();
            if (nombres is null || nombres.Length > ReglasCuenta.NombreMaximo)
            {
                errores.SetError("nombres", nombres is null ? AppResponseMessages.CompanyValidation.UnregisteredUserNamesRequired : AppResponseMessages.Dynamic.MaximumCharacters(ReglasCuenta.NombreMaximo),
                    nombres is null ? AppResponseCodes.Messages.CompanyValidation.UnregisteredUserNamesRequired : AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }

            ReglasCuenta.ValidarApellidos(errores, apellidoPaterno, apellidoMaterno, AppResponseMessages.ValidationFragments.TheirPossessive);

            if (errores.Count > 0)
            {
                return ApiResponse<UsuarioAgregado>.Invalid(errores);
            }

            var clave = ClavesTemporales.Generar();
            usuario = new Usuario
            {
                Correo = correo,
                Nombres = nombres,
                ApellidoPaterno = apellidoPaterno,
                ApellidoMaterno = apellidoMaterno,
                PasswordHash = hasher.Generar(clave),
                DebeCambiarClave = !invitaciones.Disponible
            };
            if (invitaciones.Disponible)
            {
                tokenInvitacion = invitaciones.Preparar(usuario);
            }
            else
            {
                claveTemporal = clave;
            }

            usuarios.Agregar(usuario);
        }
        else
        {
            if (!usuario.Activo)
            {
                return ApiResponse<UsuarioAgregado>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden006, AppResponseCodes.Messages.BusinessErrors.Forbidden006);
            }
            else
            {
                if (await seguridad.TieneAccesoAsync(empresaId, usuario.Id, cancellationToken))
                {
                    return ApiResponse<UsuarioAgregado>.Conflict(AppResponseMessages.BusinessErrors.Conflict028, AppResponseCodes.Messages.BusinessErrors.Conflict028);
                }
            }
        }
        // Una persona que ya administra la cuenta o accede a otra de sus empresas no vuelve a consumir un cupo.
        var permitido = await suscripciones.PuedeAgregarUsuarioAsync(cuentaId, usuario.Id == 0 ? null : usuario.Id, cancellationToken);
        if (!permitido.Status)
        {
            return ApiResponse<UsuarioAgregado>.Forbidden(permitido.Message, permitido.MessageCode);
        }

        // Si tuvo acceso y se le quitó, se reactiva la misma fila (conserva su historial).
        var acceso = usuario.Id != 0 ? await seguridad.AccesoDadoDeBajaAsync(empresaId, usuario.Id, cancellationToken) : null;
        if (acceso is null)
        {
            acceso = new EmpresaUsuario { EmpresaId = empresaId, Usuario = usuario, Perfil = perfil, PerfilId = perfil.Id };
            seguridad.AgregarAcceso(acceso);
        }
        else
        {
            acceso.Usuario = usuario;
            acceso.Perfil = perfil;
            acceso.PerfilId = perfil.Id;
            acceso.Activo = true;
            acceso.BajaEl = null;
        }

        await seguridad.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.UsuarioAgregado, empresaId, nameof(EmpresaUsuario), usuario.IdPublico.ToString(), new { usuario.Correo, Perfil = perfil.Nombre, Invitacion = tokenInvitacion is not null }, cancellationToken);

        if (invitaciones.Disponible)
        {
            var empresa = (await empresas.ObtenerAsync(empresaId, cancellationToken))?.RazonSocial ?? string.Empty;
            var invitador = (await usuarios.ObtenerPorIdPublicoAsync(usuarioActual, cancellationToken))?.NombreCompleto ?? string.Empty;
            if (esNuevo)
            {
                await invitaciones.EnviarAsync(usuario, tokenInvitacion, empresa, invitador, cancellationToken);
            }
            else
            {
                await invitaciones.AvisarAccesoAsync(usuario, empresa, invitador, perfil.Nombre, cancellationToken);
            }
        }

        return ApiResponse<UsuarioAgregado>.Ok(new UsuarioAgregado(Mapear(acceso, usuarioActual), claveTemporal) { InvitacionEnviada = tokenInvitacion is not null },
            AppResponseMessages.EndpointOperations.SeguridadAgregarUsuario, AppResponseCodes.Messages.EndpointOperations.SeguridadAgregarUsuario);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<UsuarioEmpresa>> ActualizarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, DatosAcceso datos, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return ApiResponse<UsuarioEmpresa>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden007, AppResponseCodes.Messages.BusinessErrors.Forbidden007);
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<UsuarioEmpresa>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<UsuarioEmpresa>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<UsuarioEmpresa>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return ApiResponse<UsuarioEmpresa>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, datos.PerfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return ApiResponse<UsuarioEmpresa>.Invalid("perfil", AppResponseMessages.BusinessErrors.Validation069, AppResponseCodes.Messages.BusinessErrors.Validation069);
            }

            var dejaDeSerAdmin = acceso.Perfil.EsAdministrador && acceso.Activo && (!perfil.EsAdministrador || !datos.Activo);
            if (dejaDeSerAdmin && !await QuedaOtroAdministradorAsync(empresaId, acceso.Id, cancellationToken))
            {
                return ApiResponse<UsuarioEmpresa>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden008, AppResponseCodes.Messages.BusinessErrors.Forbidden008);
            }

            acceso.Perfil = perfil;
            acceso.PerfilId = perfil.Id;
            acceso.Activo = datos.Activo;
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.UsuarioAccesoActualizado, empresaId, nameof(EmpresaUsuario), usuarioIdPublico.ToString(), new { acceso.Usuario?.Correo, Perfil = perfil.Nombre, datos.Activo }, cancellationToken);

            return ApiResponse<UsuarioEmpresa>.Ok(Mapear(acceso, usuarioActual), AppResponseMessages.EndpointOperations.SeguridadActualizarAcceso, AppResponseCodes.Messages.EndpointOperations.SeguridadActualizarAcceso);
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> QuitarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden009, AppResponseCodes.Messages.BusinessErrors.Forbidden009);
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<bool>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<bool>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            if (acceso.Perfil.EsAdministrador && acceso.Activo && !await QuedaOtroAdministradorAsync(empresaId, acceso.Id, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden008, AppResponseCodes.Messages.BusinessErrors.Forbidden008);
            }

            // Baja lógica: deja de ver la empresa (selector, panel, reportes) pero se conserva el historial.
            var ahora = reloj.GetUtcNow().UtcDateTime;
            acceso.Activo = false;
            acceso.BajaEl = ahora;
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await AuditarEmpresaAsync(empresaId, usuarioActual, AccionesAuditoria.AccesoEmpresaRetirado, acceso.Usuario, ahora, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AccesoRestablecido>> RestablecerAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return ApiResponse<AccesoRestablecido>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden010, AppResponseCodes.Messages.BusinessErrors.Forbidden010);
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<AccesoRestablecido>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        Usuario usuarioNotificado = null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<AccesoRestablecido>.NotFound(EmpresaNoEncontrada, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return ApiResponse<AccesoRestablecido>.Forbidden(MensajeSinPermisoUsuarios, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return ApiResponse<AccesoRestablecido>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            if (!(await seguridad.AdministrablesAsync(cuentaId, [acceso.UsuarioId], cancellationToken)).Contains(acceso.UsuarioId))
            {
                return ApiResponse<AccesoRestablecido>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden011, AppResponseCodes.Messages.BusinessErrors.Forbidden011);
            }

            var usuario = acceso.Usuario;
            var claveTemporal = ClavesTemporales.Generar();
            var teniaVerificacion = usuario.MfaHabilitado;
            SoporteCuentasService.Restablecer(usuario, hasher.Generar(claveTemporal));
            await seguridadCuenta.EliminarCodigosRecuperacionAsync(usuario.Id, cancellationToken);
            await seguridadCuenta.InvalidarDesafiosAsync(usuario.Id, ahora, cancellationToken);
            await seguridadCuenta.InvalidarCodigosAsync(usuario.Id, PropositoCodigoVerificacion.RecuperacionClave, ahora, cancellationToken);
            await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.CambioClave, cancellationToken: cancellationToken);
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await AuditarEmpresaAsync(empresaId, usuarioActual, AccionesAuditoria.AccesoEmpresaRestablecido, usuario, ahora, cancellationToken);
            usuarioNotificado = usuario;

            return ApiResponse<AccesoRestablecido>.Ok(new AccesoRestablecido(claveTemporal, teniaVerificacion), AppResponseMessages.EndpointOperations.SeguridadRestablecerAcceso, AppResponseCodes.Messages.EndpointOperations.SeguridadRestablecerAcceso);
        }, cancellationToken);

        if (usuarioNotificado is not null)
        {
            await avisos.NotificarAsync(usuarioNotificado, TipoAvisoSeguridad.AccesoRestablecido, ahora, cancellationToken);
        }

        return resultado;
    }

    /// <summary>Comprueba el acceso y permiso vigentes antes de modificar usuarios de la empresa.</summary>
    private async Task<bool> PuedeAdministrarSeguridadAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        var actor = await usuarios.ObtenerPorIdPublicoAsync(usuarioId, cancellationToken);
        var acceso = actor is null ? null : await usuarios.ObtenerAccesoAsync(actor.Id, empresaId, cancellationToken);

        return acceso is not null && acceso.Permisos.Contains(Permisos.SeguridadAdministrar, StringComparer.Ordinal);
    }

    /// <summary>Registra en la auditoría de la empresa quién hizo el cambio y a quién se aplicó.</summary>
    private async Task AuditarEmpresaAsync(int empresaId, Guid usuarioActual, string accion, Usuario afectado, DateTime ahora, CancellationToken cancellationToken)
    {
        var actor = await usuarios.ObtenerPorIdPublicoAsync(usuarioActual, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria
        {
            CuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken),
            EmpresaId = empresaId,
            UsuarioId = actor?.Id,
            Accion = accion,
            Entidad = nameof(Usuario),
            EntidadId = afectado.IdPublico.ToString(),
            Fecha = ahora
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="accesoId">Valor de entrada 'accesoId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<bool> QuedaOtroAdministradorAsync(int empresaId, int accesoId, CancellationToken cancellationToken)
    {
        return (await seguridad.AccesosAsync(empresaId, cancellationToken)).Any(a => a.Id != accesoId && a.Activo && a.Perfil.EsAdministrador && a.Usuario.Activo);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (string Nombre, string Descripcion, List<string> Permisos, ValidationErrors Errores) ValidarPerfil(DatosPerfilAcceso datos)
    {
        var errores = new ValidationErrors();
        var nombre = TextHelper.Clean(datos.Nombre);
        var descripcion = TextHelper.Clean(datos.Descripcion);
        if (nombre is null)
        {
            errores.SetError("nombre", AppResponseMessages.BusinessErrors.Validation070, AppResponseCodes.Messages.BusinessErrors.Validation070);
        }
        else
        {
            if (nombre.Length > 60)
            {
                errores.SetError("nombre", AppResponseMessages.BusinessErrors.Validation071, AppResponseCodes.Messages.BusinessErrors.Validation071);
            }
        }
        if (descripcion is { Length: > 200 })
        {
            errores.SetError("descripcion", AppResponseMessages.BusinessErrors.Validation030, AppResponseCodes.Messages.BusinessErrors.Validation030);
        }

        var permisos = (datos.Permisos ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (permisos.Count == 0)
        {
            errores.SetError("permisos", AppResponseMessages.BusinessErrors.Validation072, AppResponseCodes.Messages.BusinessErrors.Validation072);
        }
        else
        {
            if (permisos.FirstOrDefault(p => !Permisos.Existe(p)) is { } desconocido)
            {
                errores.SetError("permisos", AppResponseMessages.Dynamic.PermissionNotFound(desconocido), AppResponseCodes.Messages.Dynamic.PermissionNotFound);
            }
        }

        return (nombre, descripcion, permisos, errores);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="p">Valor de entrada 'p'.</param>
    /// <param name="usuarios">Valor de entrada 'usuarios'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static PerfilDetalle Mapear(Perfil p, int usuarios)
    {
        return new(
        p.IdPublico, p.Nombre, p.Descripcion, p.EsAdministrador, p.EsPredefinido,
        p.EsAdministrador ? Permisos.Todos : [.. Permisos.Todos.Where(c => p.Permisos.Any(x => x.Permiso == c))],
        usuarios);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="a">Valor de entrada 'a'.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="administrable">Indica si el usuario actual puede administrar el acceso.</param>
    /// <returns>El resultado de la operación.</returns>
    private static UsuarioEmpresa Mapear(EmpresaUsuario a, Guid usuarioActual, bool administrable = false)
    {
        var esUsted = a.Usuario.IdPublico == usuarioActual;
        return new(
        a.Usuario.IdPublico, a.Usuario.Nombres, a.Usuario.ApellidoPaterno, a.Usuario.ApellidoMaterno, a.Usuario.Correo,
        new PerfilResumen(a.Perfil.IdPublico, a.Perfil.Nombre), a.Activo && a.Usuario.Activo, a.Usuario.UltimoAcceso,
        a.Usuario.DebeCambiarClave, esUsted, administrable && !esUsted);
    }
}