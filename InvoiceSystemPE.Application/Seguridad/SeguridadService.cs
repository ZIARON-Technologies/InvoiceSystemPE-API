using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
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
public sealed record UsuarioAgregado(UsuarioEmpresa Usuario, string ClaveTemporal);

/// <summary>
/// Seguridad de la empresa activa: perfiles (de la cuenta dueña de la empresa) y usuarios con acceso.
/// Reglas: nadie cambia ni quita su propio acceso, y la empresa siempre conserva un administrador activo.
/// </summary>
public interface ISeguridadService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<IReadOnlyList<PerfilDetalle>>> PerfilesAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<PerfilDetalle>> CrearPerfilAsync(int empresaId, Guid usuarioActual, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> EliminarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<IReadOnlyList<UsuarioEmpresa>>> UsuariosAsync(int empresaId, Guid usuarioActual, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<UsuarioAgregado>> AgregarUsuarioAsync(int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<UsuarioEmpresa>> ActualizarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, DatosAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> QuitarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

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
    Task<Resultado<AccesoRestablecido>> RestablecerAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class SeguridadService(
    IRepositorioSeguridad seguridad,
    IRepositorioEmpresas empresas,
    IRepositorioUsuarios usuarios,
    IRepositorioSeguridadCuenta seguridadCuenta,
    ISuscripcionesService suscripciones,
    IHasherClave hasher,
    IAvisosSeguridad avisos,
    IRegistroAuditoria auditoria,
    TimeProvider reloj) : ISeguridadService
{
    /// <summary>
    /// Define el valor constante EmpresaNoEncontrada.
    /// </summary>
#pragma warning disable S1192
    private const string EmpresaNoEncontrada = "No encontramos la empresa activa. Vuelve a elegirla.";
    private const string Nombre = "nombre";
    /// <summary>Mensaje cuando se pierde el permiso de administrar usuarios.</summary>
    private const string MensajeSinPermisoUsuarios = "Tu acceso ya no permite administrar usuarios de esta empresa.";
#pragma warning restore S1192

    // ---------------------------------------------------------------- Perfiles
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<IReadOnlyList<PerfilDetalle>>> PerfilesAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<IReadOnlyList<PerfilDetalle>>.NoEncontrado(EmpresaNoEncontrada);
        }
        var perfiles = await seguridad.PerfilesAsync(cuentaId, cancellationToken);
        var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);

        return Resultado<IReadOnlyList<PerfilDetalle>>.Ok([.. perfiles.Select(p => Mapear(p, usos.GetValueOrDefault(p.Id)))]);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Identificador público de quien administra la seguridad.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<PerfilDetalle>> CrearPerfilAsync(int empresaId, Guid usuarioActual, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<PerfilDetalle>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var (nombre, descripcion, permisos, errores) = ValidarPerfil(datos);
            if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre, null, cancellationToken))
            {
                errores[Nombre] = "Ya existe un perfil con ese nombre.";
            }

            if (errores.Count > 0)
            {
                return Resultado<PerfilDetalle>.Invalido(errores);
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

            return Resultado<PerfilDetalle>.Ok(Mapear(perfil, 0));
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
    public async Task<Resultado<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<PerfilDetalle>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, perfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return Resultado<PerfilDetalle>.NoEncontrado("No encontramos el perfil.");
            }

            if (perfil.EsAdministrador)
            {
                return Resultado<PerfilDetalle>.Prohibido("El perfil Administrador tiene siempre todos los permisos y no se modifica.");
            }

            var (nombre, descripcion, permisos, errores) = ValidarPerfil(datos);
            if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre, perfil.Id, cancellationToken))
            {
                errores["nombre"] = "Ya existe un perfil con ese nombre.";
            }

            if (errores.Count > 0)
            {
                return Resultado<PerfilDetalle>.Invalido(errores);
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
            var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);

            return Resultado<PerfilDetalle>.Ok(Mapear(perfil, usos.GetValueOrDefault(perfil.Id)));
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
    public async Task<Resultado<bool>> EliminarPerfilAsync(int empresaId, Guid usuarioActual, Guid perfilIdPublico, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<bool>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<bool>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<bool>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, perfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return Resultado<bool>.NoEncontrado("No encontramos el perfil.");
            }

            if (perfil.EsAdministrador)
            {
                return Resultado<bool>.Prohibido("El perfil Administrador no se puede eliminar.");
            }

            var usos = await seguridad.UsosPorPerfilAsync(cuentaId, cancellationToken);
            if (usos.GetValueOrDefault(perfil.Id) > 0)
            {
                return Resultado<bool>.Conflicto("Hay usuarios con este perfil. Cámbiales el perfil antes de eliminarlo.");
            }

            if (await seguridad.TieneAccesosHistoricosAsync(perfil.Id, cancellationToken))
            {
                return Resultado<bool>.Conflicto("Este perfil conserva accesos históricos y no se puede eliminar.");
            }

            seguridad.QuitarPerfil(perfil);
            await seguridad.GuardarCambiosAsync(cancellationToken);

            return Resultado<bool>.Ok(true);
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
    public async Task<Resultado<IReadOnlyList<UsuarioEmpresa>>> UsuariosAsync(int empresaId, Guid usuarioActual, CancellationToken cancellationToken = default)
    {
        var accesos = await seguridad.AccesosAsync(empresaId, cancellationToken);
        var administrables = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is { } cuentaId
            ? await seguridad.AdministrablesAsync(cuentaId, [.. accesos.Select(a => a.UsuarioId)], cancellationToken)
            : [];

        return Resultado<IReadOnlyList<UsuarioEmpresa>>.Ok([.. accesos.Select(a => Mapear(a, usuarioActual, administrables.Contains(a.UsuarioId)))]);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<UsuarioAgregado>> AgregarUsuarioAsync(int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<UsuarioAgregado>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, () => AgregarUsuarioEnCuentaAsync(cuentaId, empresaId, usuarioActual, datos, cancellationToken), cancellationToken);
    }

    /// <summary>Valida el cupo y registra el acceso dentro del bloqueo de la cuenta.</summary>
#pragma warning disable S3776
    private async Task<Resultado<UsuarioAgregado>> AgregarUsuarioEnCuentaAsync(int cuentaId, int empresaId, Guid usuarioActual, DatosNuevoAcceso datos, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
        {
            return Resultado<UsuarioAgregado>.NoEncontrado(EmpresaNoEncontrada);
        }

        if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
        {
            return Resultado<UsuarioAgregado>.Prohibido(MensajeSinPermisoUsuarios);
        }

        var correo = ReglasCuenta.NormalizarCorreo(datos.Correo);
        if (!ReglasCuenta.EsCorreoValido(correo))
        {
            return Resultado<UsuarioAgregado>.Invalido("correo", "Escribe un correo válido. Ejemplo: nombre@empresa.pe");
        }

        var perfil = await seguridad.PerfilAsync(cuentaId, datos.PerfilIdPublico, cancellationToken);
        if (perfil is null)
        {
            return Resultado<UsuarioAgregado>.Invalido("perfil", "Elige un perfil.");
        }

        string claveTemporal = null;
        var usuario = await usuarios.ObtenerPorCorreoAsync(correo, cancellationToken);
        if (usuario is null)
        {
            // Todavía no tiene cuenta: se crea con una contraseña temporal que debe cambiar al entrar.
            var nombres = Texto.Limpiar(datos.Nombres);
            var apellidoPaterno = Texto.Limpiar(datos.ApellidoPaterno);
            var apellidoMaterno = Texto.Limpiar(datos.ApellidoMaterno);
            var errores = new Dictionary<string, string>();
            if (nombres is null || nombres.Length > ReglasCuenta.NombreMaximo)
            {
                errores["nombres"] = nombres is null ? "Ese correo aún no tiene cuenta: escribe sus nombres." : $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
            }

            ReglasCuenta.ValidarApellidos(errores, apellidoPaterno, apellidoMaterno, "su");

            if (errores.Count > 0)
            {
                return Resultado<UsuarioAgregado>.Invalido(errores);
            }

            claveTemporal = ClavesTemporales.Generar();
            usuario = new Usuario
            {
                Correo = correo,
                Nombres = nombres,
                ApellidoPaterno = apellidoPaterno,
                ApellidoMaterno = apellidoMaterno,
                PasswordHash = hasher.Generar(claveTemporal),
                DebeCambiarClave = true
            };
            usuarios.Agregar(usuario);
        }
        else
        {
            if (!usuario.Activo)
            {
                return Resultado<UsuarioAgregado>.Prohibido("Esa cuenta está desactivada. Comunícate con soporte.");
            }
            else
            {
                if (await seguridad.TieneAccesoAsync(empresaId, usuario.Id, cancellationToken))
                {
                    return Resultado<UsuarioAgregado>.Conflicto("Esa persona ya tiene acceso a esta empresa.");
                }
            }
        }
        // Una persona que ya administra la cuenta o accede a otra de sus empresas no vuelve a consumir un cupo.
        var permitido = await suscripciones.PuedeAgregarUsuarioAsync(cuentaId, usuario.Id == 0 ? null : usuario.Id, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<UsuarioAgregado>.Prohibido(permitido.Mensaje);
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

        return Resultado<UsuarioAgregado>.Ok(new UsuarioAgregado(Mapear(acceso, usuarioActual), claveTemporal));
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
    public async Task<Resultado<UsuarioEmpresa>> ActualizarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, DatosAcceso datos, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return Resultado<UsuarioEmpresa>.Prohibido("No puedes cambiar tu propio acceso. Pídeselo a otro administrador.");
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<UsuarioEmpresa>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<UsuarioEmpresa>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<UsuarioEmpresa>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return Resultado<UsuarioEmpresa>.NoEncontrado("Esa persona no tiene acceso a esta empresa.");
            }

            var perfil = await seguridad.PerfilAsync(cuentaId, datos.PerfilIdPublico, cancellationToken);
            if (perfil is null)
            {
                return Resultado<UsuarioEmpresa>.Invalido("perfil", "Elige un perfil.");
            }

            var dejaDeSerAdmin = acceso.Perfil.EsAdministrador && acceso.Activo && (!perfil.EsAdministrador || !datos.Activo);
            if (dejaDeSerAdmin && !await QuedaOtroAdministradorAsync(empresaId, acceso.Id, cancellationToken))
            {
                return Resultado<UsuarioEmpresa>.Prohibido("La empresa debe tener al menos un administrador activo.");
            }

            acceso.Perfil = perfil;
            acceso.PerfilId = perfil.Id;
            acceso.Activo = datos.Activo;
            await seguridad.GuardarCambiosAsync(cancellationToken);

            return Resultado<UsuarioEmpresa>.Ok(Mapear(acceso, usuarioActual));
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
    public async Task<Resultado<bool>> QuitarAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return Resultado<bool>.Prohibido("No puedes quitarte el acceso a ti mismo.");
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<bool>.NoEncontrado(EmpresaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<bool>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<bool>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return Resultado<bool>.NoEncontrado("Esa persona no tiene acceso a esta empresa.");
            }

            if (acceso.Perfil.EsAdministrador && acceso.Activo && !await QuedaOtroAdministradorAsync(empresaId, acceso.Id, cancellationToken))
            {
                return Resultado<bool>.Prohibido("La empresa debe tener al menos un administrador activo.");
            }

            // Baja lógica: deja de ver la empresa (selector, panel, reportes) pero se conserva el historial.
            var ahora = reloj.GetUtcNow().UtcDateTime;
            acceso.Activo = false;
            acceso.BajaEl = ahora;
            await seguridad.GuardarCambiosAsync(cancellationToken);
            await AuditarEmpresaAsync(empresaId, usuarioActual, AccionesAuditoria.AccesoEmpresaRetirado, acceso.Usuario, ahora, cancellationToken);

            return Resultado<bool>.Ok(true);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<AccesoRestablecido>> RestablecerAccesoAsync(int empresaId, Guid usuarioActual, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        if (usuarioIdPublico == usuarioActual)
        {
            return Resultado<AccesoRestablecido>.Prohibido("No puedes restablecer tu propio acceso. Usa \"¿Olvidaste tu contraseña?\" o tus códigos de recuperación.");
        }

        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<AccesoRestablecido>.NoEncontrado(EmpresaNoEncontrada);
        }

        Usuario usuarioNotificado = null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return Resultado<AccesoRestablecido>.NoEncontrado(EmpresaNoEncontrada);
            }

            if (!await PuedeAdministrarSeguridadAsync(empresaId, usuarioActual, cancellationToken))
            {
                return Resultado<AccesoRestablecido>.Prohibido(MensajeSinPermisoUsuarios);
            }

            var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return Resultado<AccesoRestablecido>.NoEncontrado("Esa persona no tiene acceso a esta empresa.");
            }

            if (!(await seguridad.AdministrablesAsync(cuentaId, [acceso.UsuarioId], cancellationToken)).Contains(acceso.UsuarioId))
            {
                return Resultado<AccesoRestablecido>.Prohibido("Esa persona administra su propia cuenta o trabaja también con otras empresas: debe recuperar su acceso con \"¿Olvidaste tu contraseña?\" o con soporte.");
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

            return Resultado<AccesoRestablecido>.Ok(new AccesoRestablecido(claveTemporal, teniaVerificacion));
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
    private static (string Nombre, string Descripcion, List<string> Permisos, Dictionary<string, string> Errores) ValidarPerfil(DatosPerfilAcceso datos)
    {
        var errores = new Dictionary<string, string>();
        var nombre = Texto.Limpiar(datos.Nombre);
        var descripcion = Texto.Limpiar(datos.Descripcion);
        if (nombre is null)
        {
            errores["nombre"] = "Escribe el nombre del perfil. Ejemplo: Caja";
        }
        else
        {
            if (nombre.Length > 60)
            {
                errores["nombre"] = "Máximo 60 caracteres.";
            }
        }
        if (descripcion is { Length: > 200 })
        {
            errores["descripcion"] = "Máximo 200 caracteres.";
        }

        var permisos = (datos.Permisos ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (permisos.Count == 0)
        {
            errores["permisos"] = "Marca al menos un permiso.";
        }
        else
        {
            if (permisos.FirstOrDefault(p => !Permisos.Existe(p)) is { } desconocido)
            {
                errores["permisos"] = $"El permiso «{desconocido}» no existe.";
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