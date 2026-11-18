using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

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
    string Apellidos,
    string Correo,
    PerfilResumen Perfil,
    bool Activo,
    DateTime? UltimoAcceso,
    bool DebeCambiarClave,
    bool EsUstedMismo);

/// <summary>
/// Correo de la persona; nombres y apellidos solo si todavía no tiene cuenta.
/// </summary>
public sealed record DatosNuevoAcceso(string Correo, string Nombres, string Apellidos, Guid PerfilIdPublico);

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
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<PerfilDetalle>> CrearPerfilAsync(int empresaId, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> EliminarPerfilAsync(int empresaId, Guid perfilIdPublico, CancellationToken cancellationToken = default);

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
}

/// <inheritdoc />
public sealed class SeguridadService(IRepositorioSeguridad seguridad, IRepositorioUsuarios usuarios, ISuscripcionesService suscripciones, IHasherClave hasher) : ISeguridadService
{

    /// <summary>
    /// Define el valor constante EmpresaNoEncontrada.
    /// </summary>
    private const string EmpresaNoEncontrada = "No encontramos la empresa activa. Vuelve a elegirla.";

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

        return Resultado<IReadOnlyList<PerfilDetalle>>.Ok(perfiles.Select(p => Mapear(p, usos.GetValueOrDefault(p.Id))).ToList());
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<PerfilDetalle>> CrearPerfilAsync(int empresaId, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
        }

        var (nombre, descripcion, permisos, errores) = ValidarPerfil(datos);
        if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre!, null, cancellationToken))
        {
            errores["nombre"] = "Ya existe un perfil con ese nombre.";
        }

        if (errores.Count > 0)
        {
            return Resultado<PerfilDetalle>.Invalido(errores);
        }

        var perfil = new Perfil
        {
            CuentaId = cuentaId,
            Nombre = nombre!,
            Descripcion = descripcion,
            Permisos = permisos.Select(p => new PerfilPermiso { Permiso = p }).ToList()
        };
        seguridad.AgregarPerfil(perfil);
        await seguridad.GuardarCambiosAsync(cancellationToken);

        return Resultado<PerfilDetalle>.Ok(Mapear(perfil, 0));
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<PerfilDetalle>> ActualizarPerfilAsync(int empresaId, Guid perfilIdPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<PerfilDetalle>.NoEncontrado(EmpresaNoEncontrada);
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
        if (errores.Count == 0 && await seguridad.ExisteNombrePerfilAsync(cuentaId, nombre!, perfil.Id, cancellationToken))
        {
            errores["nombre"] = "Ya existe un perfil con ese nombre.";
        }

        if (errores.Count > 0)
        {
            return Resultado<PerfilDetalle>.Invalido(errores);
        }

        perfil.Nombre = nombre!;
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
    }

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="perfilIdPublico">Valor de entrada 'perfilIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> EliminarPerfilAsync(int empresaId, Guid perfilIdPublico, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<bool>.NoEncontrado(EmpresaNoEncontrada);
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

        seguridad.QuitarPerfil(perfil);
        await seguridad.GuardarCambiosAsync(cancellationToken);

        return Resultado<bool>.Ok(true);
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

        return Resultado<IReadOnlyList<UsuarioEmpresa>>.Ok(accesos.Select(a => Mapear(a, usuarioActual)).ToList());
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
        var permitido = await suscripciones.PuedeAgregarUsuarioAsync(cuentaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<UsuarioAgregado>.Prohibido(permitido.Mensaje);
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
            var apellidos = Texto.Limpiar(datos.Apellidos);
            var errores = new Dictionary<string, string>();
            if (nombres is null || nombres.Length > ReglasCuenta.NombreMaximo)
            {
                errores["nombres"] = nombres is null ? "Ese correo aún no tiene cuenta: escribe sus nombres." : $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
            }

            if (apellidos is null || apellidos.Length > ReglasCuenta.NombreMaximo)
            {
                errores["apellidos"] = apellidos is null ? "Escribe sus apellidos." : $"Máximo {ReglasCuenta.NombreMaximo} caracteres.";
            }

            if (errores.Count > 0)
            {
                return Resultado<UsuarioAgregado>.Invalido(errores);
            }

            claveTemporal = ClavesTemporales.Generar();
            usuario = new Usuario
            {
                Correo = correo,
                Nombres = nombres!,
                Apellidos = apellidos!,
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
        var acceso = new EmpresaUsuario { EmpresaId = empresaId, Usuario = usuario, Perfil = perfil, PerfilId = perfil.Id };
        seguridad.AgregarAcceso(acceso);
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

        var acceso = await seguridad.AccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (acceso is null)
        {
            return Resultado<bool>.NoEncontrado("Esa persona no tiene acceso a esta empresa.");
        }

        if (acceso.Perfil.EsAdministrador && acceso.Activo && !await QuedaOtroAdministradorAsync(empresaId, acceso.Id, cancellationToken))
        {
            return Resultado<bool>.Prohibido("La empresa debe tener al menos un administrador activo.");
        }

        seguridad.QuitarAcceso(acceso);
        await seguridad.GuardarCambiosAsync(cancellationToken);

        return Resultado<bool>.Ok(true);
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
        p.EsAdministrador ? Permisos.Todos : Permisos.Todos.Where(c => p.Permisos.Any(x => x.Permiso == c)).ToList(),
        usuarios);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="a">Valor de entrada 'a'.</param>
    /// <param name="usuarioActual">Valor de entrada 'usuarioActual'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static UsuarioEmpresa Mapear(EmpresaUsuario a, Guid usuarioActual)
    {
        return new(
        a.Usuario.IdPublico, a.Usuario.Nombres, a.Usuario.Apellidos, a.Usuario.Correo,
        new PerfilResumen(a.Perfil.IdPublico, a.Perfil.Nombre), a.Activo && a.Usuario.Activo, a.Usuario.UltimoAcceso,
        a.Usuario.DebeCambiarClave, a.Usuario.IdPublico == usuarioActual);
    }
}