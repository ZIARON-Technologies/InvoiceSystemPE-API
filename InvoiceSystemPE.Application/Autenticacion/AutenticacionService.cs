using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <inheritdoc />
public sealed class AutenticacionService(
    IRepositorioUsuarios usuarios,
    IHasherClave hasher,
    IEmisorTokens emisor,
    OpcionesSesion opciones,
    TimeProvider reloj,
    ILogger<AutenticacionService> logger) : IAutenticacionService
{
    /// <summary>
    /// Límite máximo de empresas que se muestran durante la selección de empresa activa.
    /// </summary>
    private const int TopMaximo = 50;

    /// <summary>
    /// Almacena un hash de relleno para igualar el tiempo de respuesta cuando el correo no existe.
    /// </summary>
    private Lazy<string> _hashDeRelleno;

    /// <summary>
    /// Registra una cuenta y crea su suscripción de prueba. La persona debe iniciar sesión expresamente después.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ResultadoAutenticacion<bool>> RegistrarAsync(SolicitudRegistro solicitud, CancellationToken cancellationToken = default)
    {
        var correo = ReglasCuenta.NormalizarCorreo(solicitud.Correo);
        var errores = ReglasCuenta.ValidarRegistro(solicitud, correo);
        if (errores.Count > 0)
        {
            return ResultadoAutenticacion<bool>.Invalido(errores);
        }

        if (await usuarios.ExisteCorreoAsync(correo, cancellationToken))
        {
            return ResultadoAutenticacion<bool>.Falla(ErrorAutenticacion.CorreoRegistrado);
        }

        var nombres = solicitud.Nombres.Trim();
        var apellidos = solicitud.Apellidos.Trim();
        var usuario = new Usuario
        {
            Correo = correo,
            Nombres = nombres,
            Apellidos = apellidos,
            PasswordHash = hasher.Generar(solicitud.Clave),
            // Pendiente: verificación por correo (código o enlace). Mientras tanto la cuenta entra sin confirmar.
            CorreoConfirmado = false,
            UltimoAcceso = Ahora()
        };
        // La cuenta se crea con el plan de prueba y sus límites iniciales, antes de persistirla junto con el usuario.
        var inicioPrueba = Ahora();
        var cuenta = new Cuenta { Nombre = $"{nombres} {apellidos}", CorreoContacto = correo, Perfiles = PerfilesPredefinidos.Crear(), Suscripciones = [new Suscripcion { PlanId = 1, Estado = EstadoSuscripcion.Prueba, FechaInicio = inicioPrueba, FinPrueba = inicioPrueba.AddDays(30), LimitePruebaComprobantes = 100 }] };

        await usuarios.RegistrarAsync(usuario, cuenta, cancellationToken);
        logger.LogInformation("Usuario {UsuarioId} registrado", usuario.IdPublico);

        return ResultadoAutenticacion<bool>.Ok(true);
    }

    /// <summary>
    /// Valida las credenciales y abre una sesión para el usuario.
    /// </summary>
    /// <remarks>
    /// Con <see cref="OpcionesSesion.SesionUnica"/>, cierra las sesiones que el usuario tenga abiertas en otros
    /// navegadores. Si tiene una sola empresa, entra con ella; si tiene varias, la sesión empieza sin empresa y el
    /// frontend le pide elegir (así no trabaja por error en la empresa equivocada).
    /// </remarks>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ResultadoAutenticacion<Sesion>> IniciarSesionAsync(SolicitudInicioSesion solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default)
    {
        var correo = ReglasCuenta.NormalizarCorreo(solicitud.Correo);
        var usuario = correo.Length == 0 ? null : await usuarios.ObtenerPorCorreoAsync(correo, cancellationToken);
        if (usuario is null)
        {
            // Mismo trabajo que con un usuario real, para no revelar por el tiempo de respuesta si el correo existe.
            hasher.Verificar(HashDeRelleno.Value, solicitud.Clave ?? string.Empty);
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.CredencialesInvalidas);
        }

        var ahora = Ahora();
        if (usuario.BloqueadoHasta > ahora)
        {
            return ResultadoAutenticacion<Sesion>.Bloqueada(usuario.BloqueadoHasta.Value);
        }

        if (!hasher.Verificar(usuario.PasswordHash, solicitud.Clave ?? string.Empty))
        {
            usuario.IntentosFallidos++;
            if (usuario.IntentosFallidos >= ReglasCuenta.IntentosAntesDeBloquear)
            {
                usuario.IntentosFallidos = 0;
                usuario.BloqueadoHasta = ahora.Add(ReglasCuenta.DuracionBloqueo);
                await usuarios.GuardarCambiosAsync(cancellationToken);
                logger.LogWarning("Usuario {UsuarioId} bloqueado por intentos fallidos", usuario.IdPublico);
                return ResultadoAutenticacion<Sesion>.Bloqueada(usuario.BloqueadoHasta.Value);
            }

            await usuarios.GuardarCambiosAsync(cancellationToken);
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.CredencialesInvalidas);
        }

        if (!usuario.Activo)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.CuentaInactiva);
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.UltimoAcceso = ahora;
        if (opciones.SesionUnica)
        {
            await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.OtraSesion, cancellationToken: cancellationToken);
        }

        var empresas = await usuarios.BuscarEmpresasAsync(usuario.Id, null, 2, cancellationToken: cancellationToken);
        var empresa = empresas.Total == 1 ? await usuarios.ObtenerAccesoRecienteAsync(usuario.Id, cancellationToken) : null;

        return ResultadoAutenticacion<Sesion>.Ok(await AbrirSesionAsync(usuario, empresa, Guid.NewGuid(), cliente, cancellationToken));
    }

    /// <summary>
    /// Renueva una sesión válida y rota su token de refresco.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ResultadoAutenticacion<Sesion>> RenovarAsync(string tokenRefresco, ClienteSesion cliente, CancellationToken cancellationToken = default)
    {
        // Primero valida que el token no esté vencido, revocado o asociado a una sesión reemplazada.
        var (anterior, error) = await ValidarTokenAsync(tokenRefresco, cancellationToken);
        if (anterior is null)
        {
            return ResultadoAutenticacion<Sesion>.Falla(error);
        }

        // La empresa de la sesión, si el usuario todavía tiene acceso a ella.
        var empresa = anterior.EmpresaId is { } empresaId
            ? await usuarios.ObtenerAccesoAsync(anterior.UsuarioId, empresaId, cancellationToken)
            : null;

        // La rotación invalida el token anterior antes de emitir el nuevo para impedir su reutilización.
        anterior.Revocar(Ahora(), MotivoRevocacion.Renovacion);

        return ResultadoAutenticacion<Sesion>.Ok(await AbrirSesionAsync(anterior.Usuario, empresa, anterior.Sesion, cliente, cancellationToken));
    }

    /// <summary>
    /// Revoca el token de refresco recibido para cerrar la sesión actual.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task CerrarSesionAsync(string tokenRefresco, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenRefresco))
        {
            return;
        }

        var token = await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken);
        if (token is { RevocadoEl: null })
        {
            token.Revocar(Ahora(), MotivoRevocacion.CierreSesion);
            await usuarios.GuardarCambiosAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Cambia la empresa activa después de comprobar el acceso vigente del usuario.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ResultadoAutenticacion<Sesion>> CambiarEmpresaAsync(string tokenRefresco, Guid empresaIdPublico, ClienteSesion cliente, CancellationToken cancellationToken = default)
    {
        var (anterior, error) = await ValidarTokenAsync(tokenRefresco, cancellationToken);
        if (anterior is null)
        {
            return ResultadoAutenticacion<Sesion>.Falla(error);
        }

        // Nunca acepta la empresa solicitada sin comprobar que siga perteneciendo al usuario de la sesión.
        var empresa = await usuarios.ObtenerAccesoAsync(anterior.UsuarioId, empresaIdPublico, cancellationToken);
        if (empresa is null)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.EmpresaNoPermitida);
        }

        anterior.Revocar(Ahora(), MotivoRevocacion.Renovacion);

        return ResultadoAutenticacion<Sesion>.Ok(await AbrirSesionAsync(anterior.Usuario, empresa, anterior.Sesion, cliente, cancellationToken));
    }

    /// <summary>
    /// Busca las empresas a las que tiene acceso un usuario para permitir seleccionar la empresa activa.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<PaginaEmpresas> BuscarEmpresasAsync(Guid usuarioIdPublico, string texto, int top, int pagina = 1, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return new PaginaEmpresas([], 0);
        }

        top = Math.Clamp(top, 1, TopMaximo);
        var saltar = (Math.Max(pagina, 1) - 1) * top;

        return await usuarios.BuscarEmpresasAsync(usuario.Id, texto?.Trim(), top, saltar, cancellationToken);
    }

    /// <summary>
    /// Registra una solicitud de recuperación sin revelar si el correo existe.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SolicitarRecuperacionAsync(string correo, CancellationToken cancellationToken = default)
    {
        // Pendiente (ver docs/PENDIENTES.md): generar un token de un solo uso y enviar el enlace por correo.
        logger.LogInformation("Solicitud de recuperación de contraseña recibida (envío de correo pendiente de implementar)");

        return Task.CompletedTask;
    }

    /// <summary>
    /// Busca el token. Si llega uno que ya se renovó, se asume robo y se cierran todas las sesiones del usuario. Si se
    /// cerró porque el usuario entró desde otro lado (sesión única), se avisa con <see cref="ErrorAutenticacion.SesionReemplazada"/>.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(TokenRefresco Token, ErrorAutenticacion Error)> ValidarTokenAsync(string tokenRefresco, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tokenRefresco))
        {
            return (null, ErrorAutenticacion.SesionInvalida);
        }

        var ahora = Ahora();
        var token = await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken);
        if (token is null || token.Expira <= ahora)
        {
            return (null, ErrorAutenticacion.SesionInvalida);
        }

        if (token.MotivoRevocacion == MotivoRevocacion.OtraSesion)
        {
            return (null, ErrorAutenticacion.SesionReemplazada);
        }

        if (token.MotivoRevocacion is MotivoRevocacion.CierreSesion or MotivoRevocacion.CambioClave or MotivoRevocacion.Seguridad)
        {
            return (null, ErrorAutenticacion.SesionInvalida);
        }

        if (token.RevocadoEl is not null)
        {
            logger.LogWarning("Se reutilizó un token de refresco revocado del usuario {UsuarioId}: se cierran todas sus sesiones", token.Usuario.IdPublico);
            await usuarios.RevocarTokensAsync(token.UsuarioId, ahora, MotivoRevocacion.Seguridad, cancellationToken: cancellationToken);
            await usuarios.GuardarCambiosAsync(cancellationToken);
            return (null, ErrorAutenticacion.SesionInvalida);
        }

        if (!token.Usuario.Activo)
        {
            return (null, ErrorAutenticacion.CuentaInactiva);
        }

        return (token, default);
    }

    /// <summary>Emite el token de refresco (cookie) y el de acceso de la sesión <paramref name="sesion"/>.</summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Sesion> AbrirSesionAsync(Usuario usuario, AccesoEmpresa empresa, Guid sesion, ClienteSesion cliente, CancellationToken cancellationToken)
    {
        var ahora = Ahora();
        var tokenRefresco = TokensRefresco.Generar();
        var expiraRefresco = ahora.AddDays(opciones.DiasRefresco);

        usuarios.AgregarToken(new TokenRefresco
        {
            UsuarioId = usuario.Id,
            Usuario = usuario,
            Sesion = sesion,
            HashToken = TokensRefresco.Hash(tokenRefresco),
            Expira = expiraRefresco,
            EmpresaId = empresa?.EmpresaId,
            Ip = Recortar(cliente.Ip, 45),
            Navegador = Recortar(cliente.Navegador, 300)
        });

        if (empresa is not null)
        {
            await usuarios.MarcarUsoAsync(usuario.Id, empresa.EmpresaId, ahora, cancellationToken);
        }

        await usuarios.GuardarCambiosAsync(cancellationToken);

        var acceso = emisor.Emitir(usuario, empresa, sesion);
        var totalEmpresas = (await usuarios.BuscarEmpresasAsync(usuario.Id, null, 1, cancellationToken: cancellationToken)).Total;

        return new Sesion(
            acceso.Token,
            acceso.Expira,
            tokenRefresco,
            expiraRefresco,
            new UsuarioSesion(usuario.IdPublico, usuario.Nombres, usuario.Apellidos, usuario.Correo, usuario.CorreoConfirmado, usuario.DebeCambiarClave),
            empresa is null ? null : new EmpresaSesion(empresa.IdPublico, empresa.Ruc, empresa.RazonSocial, empresa.Perfil, empresa.Permisos),
            totalEmpresas);
    }

    /// <summary>
    /// Obtiene la fecha y hora actuales en formato UTC.
    /// </summary>
    /// <returns>La fecha y hora UTC proporcionadas por el reloj configurado.</returns>
    private DateTime Ahora()
    {
        return reloj.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Limita un texto a la cantidad máxima de caracteres indicada.
    /// </summary>
    /// <param name="texto">Texto que se evaluará y, si corresponde, se recortará.</param>
    /// <param name="maximo">Cantidad máxima de caracteres que puede conservar el resultado.</param>
    /// <returns>El texto original, recortado o <see langword="null"/> cuando no se recibió texto.</returns>
    private static string Recortar(string texto, int maximo)
    {
        return texto is null ? null : texto.Length <= maximo ? texto : texto[..maximo];
    }

    /// <summary>
    /// Hash de una contraseña cualquiera, para igualar el tiempo de respuesta cuando el correo no existe.
    /// </summary>
    private Lazy<string> HashDeRelleno
    {
        get
        {
            return _hashDeRelleno ??= new Lazy<string>(() => hasher.Generar(Guid.NewGuid().ToString()));
        }
    }

}