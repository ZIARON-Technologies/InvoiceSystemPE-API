using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class AutenticacionService(
    IRepositorioUsuarios usuarios,
    IHasherClave hasher,
    IEmisorTokens emisor,
    IServicioCorreo correoServicio,
    IAvisosSeguridad avisos,
    IServicioVerificacion verificacion,
    IRepositorioSeguridadCuenta seguridad,
    IProtectorDatosSensibles protector,
    OpcionesCorreo opcionesCorreo,
    OpcionesMfa opcionesMfa,
    OpcionesSeguridadCuenta seguridadCuenta,
    OpcionesSesion opciones,
    OpcionesPrueba opcionesPrueba,
    IRepositorioSuscripciones planes,
    TimeProvider reloj,
    ILogger<AutenticacionService> logger) : IAutenticacionService
{
    /// <summary>
    /// Límite máximo de empresas que se muestran durante la selección de empresa activa.
    /// </summary>
    private const int TopMaximo = 50;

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
        var apellidoPaterno = solicitud.ApellidoPaterno.Trim();
        var apellidoMaterno = solicitud.ApellidoMaterno.Trim();
        var usuario = new Usuario
        {
            Correo = correo,
            Nombres = nombres,
            ApellidoPaterno = apellidoPaterno,
            ApellidoMaterno = apellidoMaterno,
            PasswordHash = hasher.Generar(solicitud.Clave),
            // Pendiente: verificación por correo (código o enlace). Mientras tanto la cuenta entra sin confirmar.
            CorreoConfirmado = false,
            UltimoAcceso = Ahora()
        };
        // La cuenta se crea con el plan de prueba y sus límites iniciales, antes de persistirla junto con el usuario.
        var cuenta = await CuentaEnPrueba.CrearAsync(usuario, opcionesPrueba, planes, reloj, cancellationToken);

        await usuarios.RegistrarAsync(usuario, cuenta, cancellationToken);
        await SolicitarConfirmacionCorreoAsync(usuario.Correo, cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Usuario {UsuarioId} registrado", usuario.IdPublico);
        }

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
            return await RegistrarFalloAsync(usuario, ahora, ErrorAutenticacion.CredencialesInvalidas, cancellationToken);
        }

        if (!usuario.Activo)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.CuentaInactiva);
        }

        if (opcionesCorreo.RequiereConfirmacion && !usuario.CorreoConfirmado)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.CorreoSinConfirmar);
        }

        if (usuario.MfaHabilitado)
        {
            // La contraseña es correcta, pero todavía no se abre sesión ni se reinician los intentos fallidos: el
            // navegador recibe solo un desafío temporal y debe presentar el código del segundo factor.
            var desafio = new DesafioMfa { UsuarioId = usuario.Id, Usuario = usuario, Expira = ahora.AddMinutes(opcionesMfa.MinutosDesafio) };
            await seguridad.AgregarDesafioAsync(desafio, ahora, cancellationToken);
            await usuarios.GuardarCambiosAsync(cancellationToken);
            var canales = CanalesRespaldo(usuario);
            return ResultadoAutenticacion<Sesion>.SegundoFactor(new DesafioSegundoFactor(desafio.IdPublico, desafio.Expira,
                canales.Count > 0 ? Telefonos.Enmascarar(usuario.Telefono) : null, canales));
        }

        return ResultadoAutenticacion<Sesion>.Ok(await CompletarInicioAsync(usuario, ahora, cliente, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ResultadoAutenticacion<Sesion>> VerificarSegundoFactorAsync(SolicitudSegundoFactor solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var desafio = solicitud?.Desafio is { } id && id != Guid.Empty ? await seguridad.ObtenerDesafioAsync(id, cancellationToken) : null;
        if (desafio is null || desafio.ConsumidoEl is not null || desafio.Expira <= ahora || desafio.Intentos >= opcionesMfa.IntentosDesafio)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.DesafioVencido);
        }

        var usuario = desafio.Usuario;
        if (!usuario.Activo || !usuario.MfaHabilitado)
        {
            desafio.ConsumidoEl = ahora;
            await usuarios.GuardarCambiosAsync(cancellationToken);
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.DesafioVencido);
        }

        if (usuario.BloqueadoHasta > ahora)
        {
            return ResultadoAutenticacion<Sesion>.Bloqueada(usuario.BloqueadoHasta.Value);
        }

        var esRecuperacion = CodigosRecuperacion.TieneFormato(solicitud.Codigo);
        var valido = esRecuperacion
            ? await seguridad.ConsumirCodigoYDesafioAsync(desafio, CodigosRecuperacion.Hash(solicitud.Codigo), ahora, opcionesMfa.IntentosDesafio, cancellationToken)
            : await ValidarTotpAsync(usuario, solicitud.Codigo, ahora, cancellationToken);
        if (!valido && !esRecuperacion && desafio.CodigoTelefonoEnviado && Telefonos.AE164(usuario.Telefono) is { } destino)
        {
            // Respaldo: el código que el proveedor envió al celular verificado.
            valido = await verificacion.ComprobarCodigoAsync(destino, CodigosVerificacion.Normalizar(solicitud.Codigo), cancellationToken);
        }

        if (!valido)
        {
            // Cada código incorrecto consume un intento del desafío y cuenta para el bloqueo progresivo de la cuenta.
            if (!await seguridad.RegistrarFalloDesafioAsync(desafio, ahora, opcionesMfa.IntentosDesafio, cancellationToken))
            {
                return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.DesafioVencido);
            }

            return await RegistrarFalloAsync(usuario, ahora, ErrorAutenticacion.SegundoFactorInvalido, cancellationToken);
        }

        if (!esRecuperacion && !await seguridad.ConsumirDesafioAsync(desafio, ahora, opcionesMfa.IntentosDesafio, cancellationToken))
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.DesafioVencido);
        }
        return ResultadoAutenticacion<Sesion>.Ok(await CompletarInicioAsync(usuario, ahora, cliente, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ResultadoAutenticacion<string>> EnviarCodigoTelefonoDesafioAsync(SolicitudCodigoTelefonoDesafio solicitud, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var desafio = solicitud?.Desafio is { } id && id != Guid.Empty ? await seguridad.ObtenerDesafioAsync(id, cancellationToken) : null;
        if (desafio is null || desafio.ConsumidoEl is not null || desafio.Expira <= ahora || desafio.Intentos >= opcionesMfa.IntentosDesafio
            || desafio.CodigoTelefonoEnviado)
        {
            // Un solo envío por desafío: para pedir otro hay que volver a iniciar sesión.
            return ResultadoAutenticacion<string>.Falla(ErrorAutenticacion.DesafioVencido);
        }

        var usuario = desafio.Usuario;
        if (!CanalesRespaldo(usuario).Contains(solicitud.Canal) || Telefonos.AE164(usuario.Telefono) is not { } destino
            || !await verificacion.EnviarCodigoAsync(destino, solicitud.Canal, cancellationToken))
        {
            return ResultadoAutenticacion<string>.Falla(ErrorAutenticacion.RespaldoNoDisponible);
        }

        desafio.CodigoTelefonoEnviado = true;
        await usuarios.GuardarCambiosAsync(cancellationToken);

        return ResultadoAutenticacion<string>.Ok(Telefonos.Enmascarar(usuario.Telefono));
    }

    /// <inheritdoc />
    public async Task SolicitarCodigoRecuperacionAsync(string correo, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is { Activo: true })
        {
            await EnviarCodigoAsync(usuario, PropositoCodigoVerificacion.RecuperacionClave, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task SolicitarCodigoConfirmacionAsync(string correo, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is { Activo: true, CorreoConfirmado: false })
        {
            await EnviarCodigoAsync(usuario, PropositoCodigoVerificacion.ConfirmacionCorreo, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ConfirmarCorreoConCodigoAsync(string correo, string codigo, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is { CorreoConfirmado: true })
        {
            // Ya estaba confirmado: no hay nada que hacer (y no se revela nada distinto de un código correcto).
            return Resultado<bool>.Ok(true);
        }

        if (usuario is null)
        {
            await ComprobarCodigoAsync(null, PropositoCodigoVerificacion.ConfirmacionCorreo, codigo, ahora, cancellationToken);
            return Resultado<bool>.Invalido("codigo", CodigoIncorrecto);
        }

        var confirmado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (usuario.CorreoConfirmado)
            {
                return true;
            }

            if (!await ComprobarCodigoAsync(usuario, PropositoCodigoVerificacion.ConfirmacionCorreo, codigo, Ahora(), cancellationToken))
            {
                return false;
            }

            await MarcarCorreoConfirmadoAsync(usuario, Ahora(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!confirmado)
        {
            return Resultado<bool>.Invalido("codigo", CodigoIncorrecto);
        }

        return Resultado<bool>.Ok(true);
    }

    /// <inheritdoc />
    public async Task<ResultadoAutenticacion<TokenAcceso>> ReautenticarAsync(Guid usuarioIdPublico, Guid sesion, Guid? empresaIdPublico, SolicitudReautenticacion solicitud, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return ResultadoAutenticacion<TokenAcceso>.Falla(ErrorAutenticacion.SesionInvalida);
        }

        if (usuario.BloqueadoHasta > ahora)
        {
            return ResultadoAutenticacion<TokenAcceso>.Bloqueada(usuario.BloqueadoHasta.Value);
        }

        if (!hasher.Verificar(usuario.PasswordHash, solicitud?.Clave ?? string.Empty))
        {
            return Convertir(await RegistrarFalloAsync(usuario, ahora, ErrorAutenticacion.CredencialesInvalidas, cancellationToken));
        }

        if (usuario.MfaHabilitado)
        {
            var codigo = solicitud?.Codigo;
            var valido = !string.IsNullOrWhiteSpace(codigo)
                && (CodigosRecuperacion.TieneFormato(codigo)
                    ? await UsarCodigoRecuperacionAsync(usuario, codigo, ahora, cancellationToken)
                    : await ValidarTotpAsync(usuario, codigo, ahora, cancellationToken));
            if (!valido)
            {
                return Convertir(await RegistrarFalloAsync(usuario, ahora, ErrorAutenticacion.SegundoFactorInvalido, cancellationToken));
            }
        }

        var empresa = empresaIdPublico is { } id ? await usuarios.ObtenerAccesoAsync(usuario.Id, id, cancellationToken) : null;
        ReiniciarEstadoBloqueo(usuario);
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await avisos.RegistrarAsync(usuario, AccionesAuditoria.Reautenticacion, ahora, cancellationToken: cancellationToken);

        return ResultadoAutenticacion<TokenAcceso>.Ok(emisor.Emitir(usuario, empresa, sesion, ahora));
    }

    /// <summary>Mensaje único para cualquier código de correo incorrecto, vencido o inexistente.</summary>
    private const string CodigoIncorrecto = "El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.";

    /// <inheritdoc />
    public async Task<Resultado<bool>> RestablecerClaveConCodigoAsync(string correo, string codigo, string claveNueva, CancellationToken cancellationToken = default)
    {
        if (ReglasCuenta.ValidarClave(claveNueva) is { } errorClave)
        {
            return Resultado<bool>.Invalido("claveNueva", errorClave);
        }

        var ahora = Ahora();
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is null)
        {
            await ComprobarCodigoAsync(null, PropositoCodigoVerificacion.RecuperacionClave, codigo, ahora, cancellationToken);
            return Resultado<bool>.Invalido("codigo", CodigoIncorrecto);
        }

        var cambiado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!await ComprobarCodigoAsync(usuario, PropositoCodigoVerificacion.RecuperacionClave, codigo, Ahora(), cancellationToken))
            {
                return false;
            }

            await CambiarClaveRecuperadaAsync(usuario, claveNueva, Ahora(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!cambiado)
        {
            return Resultado<bool>.Invalido("codigo", CodigoIncorrecto);
        }

        await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.ClaveCambiada, Ahora(), cancellationToken);

        return Resultado<bool>.Ok(true);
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
        if (string.IsNullOrWhiteSpace(tokenRefresco) || await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken) is not { } observado)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.SesionInvalida);
        }

        return await usuarios.EjecutarConBloqueoAsync(observado.Usuario, async () =>
        {
            await usuarios.RecargarTokenAsync(observado, cancellationToken);
            var (anterior, error) = await ValidarTokenAsync(tokenRefresco, cancellationToken);
            if (anterior is null)
            {
                return ResultadoAutenticacion<Sesion>.Falla(error);
            }

            var empresa = anterior.EmpresaId is { } empresaId ? await usuarios.ObtenerAccesoAsync(anterior.UsuarioId, empresaId, cancellationToken) : null;
            anterior.Revocar(Ahora(), MotivoRevocacion.Renovacion);
            return ResultadoAutenticacion<Sesion>.Ok(await AbrirSesionAsync(anterior.Usuario, empresa, anterior.Sesion, cliente, cancellationToken));
        }, cancellationToken);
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
        if (token is not null)
        {
            await usuarios.EjecutarConBloqueoAsync(token.Usuario, async () =>
            {
                await usuarios.RecargarTokenAsync(token, cancellationToken);
                if (token.Expira > Ahora())
                {
                    await usuarios.RevocarSesionAsync(token.UsuarioId, token.Sesion, Ahora(), cancellationToken);
                    await usuarios.GuardarCambiosAsync(cancellationToken);
                }

                return true;
            }, cancellationToken);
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
        if (string.IsNullOrWhiteSpace(tokenRefresco) || await usuarios.ObtenerTokenAsync(TokensRefresco.Hash(tokenRefresco), cancellationToken) is not { } observado)
        {
            return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.SesionInvalida);
        }

        return await usuarios.EjecutarConBloqueoAsync(observado.Usuario, async () =>
        {
            await usuarios.RecargarTokenAsync(observado, cancellationToken);
            var (anterior, error) = await ValidarTokenAsync(tokenRefresco, cancellationToken);
            if (anterior is null)
            {
                return ResultadoAutenticacion<Sesion>.Falla(error);
            }

            var empresa = await usuarios.ObtenerAccesoAsync(anterior.UsuarioId, empresaIdPublico, cancellationToken);
            if (empresa is null)
            {
                return ResultadoAutenticacion<Sesion>.Falla(ErrorAutenticacion.EmpresaNoPermitida);
            }

            anterior.Revocar(Ahora(), MotivoRevocacion.Renovacion);
            return ResultadoAutenticacion<Sesion>.Ok(await AbrirSesionAsync(anterior.Usuario, empresa, anterior.Sesion, cliente, cancellationToken));
        }, cancellationToken);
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
    public async Task SolicitarRecuperacionAsync(string correo, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is not { Activo: true } || !PuedeEnviarCorreo(usuario, Ahora()))
        {
            return;
        }

        var token = TokensUnSoloUso.Generar();
        usuario.HashTokenRecuperacionClave = TokensUnSoloUso.Hash(token);
        usuario.TokenRecuperacionClaveExpira = Ahora().AddMinutes(opcionesCorreo.MinutosVigenciaToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await correoServicio.EnviarAsync(new CorreoRestablecimientoClave(usuario.Correo, usuario.Nombres, token, opcionesCorreo.MinutosVigenciaToken), cancellationToken);
    }

    /// <inheritdoc />
    public async Task SolicitarConfirmacionCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is not { Activo: true, CorreoConfirmado: false } || !PuedeEnviarCorreo(usuario, Ahora()))
        {
            return;
        }

        var token = TokensUnSoloUso.Generar();
        usuario.HashTokenConfirmacionCorreo = TokensUnSoloUso.Hash(token);
        usuario.TokenConfirmacionCorreoExpira = Ahora().AddMinutes(opcionesCorreo.MinutosVigenciaToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await correoServicio.EnviarAsync(new CorreoConfirmacion(usuario.Correo, usuario.Nombres, token, opcionesCorreo.MinutosVigenciaToken), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ConfirmarCorreoAsync(string token, CancellationToken cancellationToken = default)
    {
        var usuario = await BuscarTokenConfirmacionAsync(token, cancellationToken);
        if (usuario is null)
        {
            return Resultado<bool>.Invalido("token", "Este enlace de confirmación no es válido o ya venció.");
        }

        var confirmado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo || usuario.HashTokenConfirmacionCorreo != TokensUnSoloUso.Hash(token) || usuario.TokenConfirmacionCorreoExpira is not { } vence || vence <= Ahora())
            {
                return false;
            }

            await MarcarCorreoConfirmadoAsync(usuario, Ahora(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!confirmado)
        {
            return Resultado<bool>.Invalido("token", "Este enlace de confirmación no es válido o ya venció.");
        }

        return Resultado<bool>.Ok(true);
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> RestablecerClaveAsync(string token, string claveNueva, CancellationToken cancellationToken = default)
    {
        if (ReglasCuenta.ValidarClave(claveNueva) is { } error)
        {
            return Resultado<bool>.Invalido("claveNueva", error);
        }

        var usuario = await BuscarTokenRecuperacionAsync(token, cancellationToken);
        if (usuario is null)
        {
            return Resultado<bool>.Invalido("token", "Este enlace de recuperación no es válido o ya venció.");
        }

        var cambiado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo || usuario.HashTokenRecuperacionClave != TokensUnSoloUso.Hash(token) || usuario.TokenRecuperacionClaveExpira is not { } vence || vence <= Ahora())
            {
                return false;
            }

            await CambiarClaveRecuperadaAsync(usuario, claveNueva, Ahora(), cancellationToken);
            return true;
        }, cancellationToken);
        if (!cambiado)
        {
            return Resultado<bool>.Invalido("token", "Este enlace de recuperación no es válido o ya venció.");
        }

        await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.ClaveCambiada, Ahora(), cancellationToken);

        return Resultado<bool>.Ok(true);
    }

    /// <summary>
    /// Guarda la contraseña nueva, anula enlaces y códigos de recuperación, quita el bloqueo y cierra todas las
    /// sesiones. La verificación en dos pasos se mantiene: el siguiente inicio de sesión la seguirá pidiendo.
    /// </summary>
    private async Task CambiarClaveRecuperadaAsync(Usuario usuario, string claveNueva, DateTime ahora, CancellationToken cancellationToken)
    {
        usuario.PasswordHash = hasher.Generar(claveNueva);
        usuario.DebeCambiarClave = false;
        ReiniciarEstadoBloqueo(usuario);
        usuario.HashTokenRecuperacionClave = null;
        usuario.TokenRecuperacionClaveExpira = null;
        await seguridad.InvalidarCodigosAsync(usuario.Id, PropositoCodigoVerificacion.RecuperacionClave, ahora, cancellationToken);
        await seguridad.InvalidarDesafiosAsync(usuario.Id, ahora, cancellationToken);
        await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.CambioClave, cancellationToken: cancellationToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Genera, guarda (solo su hash) y envía un código de 6 dígitos. Un código nuevo anula los anteriores del mismo
    /// propósito. No hace nada sin medio de correo o si la cuenta ya pidió demasiados correos en la última hora.
    /// </summary>
    private async Task EnviarCodigoAsync(Usuario usuario, PropositoCodigoVerificacion proposito, CancellationToken cancellationToken)
    {
        var ahora = Ahora();
        if (!PuedeEnviarCorreo(usuario, ahora))
        {
            return;
        }

        var codigo = CodigosVerificacion.Generar();
        await seguridad.InvalidarCodigosAsync(usuario.Id, proposito, ahora, cancellationToken);
        seguridad.AgregarCodigo(new CodigoVerificacion
        {
            UsuarioId = usuario.Id,
            Proposito = proposito,
            HashCodigo = hasher.Generar(codigo),
            CreadoEl = ahora,
            Expira = ahora.AddMinutes(opcionesCorreo.MinutosVigenciaCodigo)
        });
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await correoServicio.EnviarAsync(new CorreoCodigo(usuario.Correo, usuario.Nombres, proposito, codigo, opcionesCorreo.MinutosVigenciaCodigo), cancellationToken);
    }

    /// <summary>
    /// Comprueba el código vigente de un propósito: cada error suma un intento y, al llegar al máximo, el código deja de
    /// servir. Sin usuario o sin código vigente hace el mismo trabajo, para no revelar si el correo existe.
    /// </summary>
    private async Task<bool> ComprobarCodigoAsync(Usuario usuario, PropositoCodigoVerificacion proposito, string codigo, DateTime ahora, CancellationToken cancellationToken)
    {
        var pendiente = usuario is { Activo: true }
            ? await seguridad.ObtenerCodigoVigenteAsync(usuario.Id, proposito, ahora, cancellationToken)
            : null;
        if (pendiente is null || pendiente.Intentos >= opcionesCorreo.IntentosCodigo)
        {
            hasher.Verificar(HashDeRelleno.Value, CodigosVerificacion.Normalizar(codigo));
            return false;
        }

        if (!hasher.Verificar(pendiente.HashCodigo, CodigosVerificacion.Normalizar(codigo)))
        {
            pendiente.Intentos++;
            if (pendiente.Intentos >= opcionesCorreo.IntentosCodigo)
            {
                pendiente.ConsumidoEl = ahora;
            }

            await usuarios.GuardarCambiosAsync(cancellationToken);
            return false;
        }

        pendiente.ConsumidoEl = ahora;
        return true;
    }

    /// <summary>
    /// Límite por cuenta de correos de enlace o código (ventana de una hora), además del límite por IP. Si se puede,
    /// cuenta el envío; el llamador guarda los cambios.
    /// </summary>
    private bool PuedeEnviarCorreo(Usuario usuario, DateTime ahora)
    {
        if (!correoServicio.Disponible)
        {
            return false;
        }

        if (usuario.EnviosCorreoDesde is not { } desde || ahora >= desde.AddHours(1))
        {
            usuario.EnviosCorreoDesde = ahora;
            usuario.EnviosCorreo = 0;
        }

        if (usuario.EnviosCorreo >= opcionesCorreo.EnviosPorHora)
        {
            logger.LogWarning("Usuario {UsuarioId} alcanzó el límite de correos por hora", usuario.IdPublico);
            return false;
        }

        usuario.EnviosCorreo++;
        return true;
    }

    /// <summary>Marca el correo como confirmado y anula enlaces y códigos pendientes de confirmación.</summary>
    private async Task MarcarCorreoConfirmadoAsync(Usuario usuario, DateTime ahora, CancellationToken cancellationToken)
    {
        usuario.CorreoConfirmado = true;
        usuario.HashTokenConfirmacionCorreo = null;
        usuario.TokenConfirmacionCorreoExpira = null;
        await seguridad.InvalidarCodigosAsync(usuario.Id, PropositoCodigoVerificacion.ConfirmacionCorreo, ahora, cancellationToken);
        await usuarios.GuardarCambiosAsync(cancellationToken);
        await avisos.RegistrarAsync(usuario, AccionesAuditoria.CorreoConfirmado, ahora, cancellationToken: cancellationToken);
    }

    /// <summary>Canales para enviar un código de respaldo: solo con el celular verificado y proveedor disponible.</summary>
    private List<CanalVerificacion> CanalesRespaldo(Usuario usuario)
    {
        return usuario.TelefonoVerificado && Telefonos.AE164(usuario.Telefono) is not null
            ? [.. Enum.GetValues<CanalVerificacion>().Where(verificacion.EstaDisponible)]
            : [];
    }

    /// <summary>Pasa un resultado de inicio de sesión fallido al tipo de la reautenticación.</summary>
    private static ResultadoAutenticacion<TokenAcceso> Convertir(ResultadoAutenticacion<Sesion> fallo)
    {
        return fallo.BloqueadoHasta is { } hasta
            ? ResultadoAutenticacion<TokenAcceso>.Bloqueada(hasta)
            : ResultadoAutenticacion<TokenAcceso>.Falla(fallo.Error.Value);
    }

    /// <summary>
    /// Suma un intento fallido (contraseña o segundo factor) y aplica el bloqueo progresivo al llegar al límite.
    /// </summary>
    private async Task<ResultadoAutenticacion<Sesion>> RegistrarFalloAsync(Usuario usuario, DateTime ahora, ErrorAutenticacion error, CancellationToken cancellationToken)
    {
        var (bloqueado, nuevoBloqueo) = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (usuario.BloqueadoHasta > ahora)
            {
                return (true, false);
            }

            ReiniciarEscaladaSiCorresponde(usuario, ahora);
            usuario.IntentosFallidos++;
            usuario.UltimoIntentoFallido = ahora;
            var superaLimite = usuario.IntentosFallidos >= seguridadCuenta.IntentosAntesDeBloquear;
            if (superaLimite)
            {
                usuario.IntentosFallidos = 0;
                usuario.BloqueosConsecutivos++;
                usuario.BloqueadoHasta = ahora.Add(seguridadCuenta.DuracionBloqueo(usuario.BloqueosConsecutivos));
            }

            await usuarios.GuardarCambiosAsync(cancellationToken);
            return (superaLimite, superaLimite);
        }, cancellationToken);
        if (bloqueado)
        {
            if (!nuevoBloqueo)
            {
                return ResultadoAutenticacion<Sesion>.Bloqueada(usuario.BloqueadoHasta.Value);
            }

            logger.LogWarning("Usuario {UsuarioId} bloqueado por intentos fallidos", usuario.IdPublico);
            await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.CuentaBloqueada, ahora, cancellationToken);
            return ResultadoAutenticacion<Sesion>.Bloqueada(usuario.BloqueadoHasta.Value);
        }

        await avisos.RegistrarAsync(usuario, AccionesAuditoria.IntentoFallido, ahora,
            error == ErrorAutenticacion.SegundoFactorInvalido ? "{\"paso\":\"codigo\"}" : "{\"paso\":\"clave\"}", cancellationToken);
        return ResultadoAutenticacion<Sesion>.Falla(error);
    }

    /// <summary>Último paso del inicio de sesión: limpia los fallos, aplica la sesión única y abre la sesión.</summary>
    private async Task<Sesion> CompletarInicioAsync(Usuario usuario, DateTime ahora, ClienteSesion cliente, CancellationToken cancellationToken)
    {
        ReiniciarEstadoBloqueo(usuario);
        usuario.UltimoAcceso = ahora;
        if (opciones.SesionUnica)
        {
            await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.OtraSesion, cancellationToken: cancellationToken);
        }

        var empresas = await usuarios.BuscarEmpresasAsync(usuario.Id, null, 2, cancellationToken: cancellationToken);
        var empresa = empresas.Total == 1 ? await usuarios.ObtenerAccesoRecienteAsync(usuario.Id, cancellationToken) : null;
        var (tuvoSesiones, navegadorConocido) = await usuarios.HistorialNavegadorAsync(usuario.Id, Recortar(cliente.Navegador, 300), cancellationToken);

        var sesion = await AbrirSesionAsync(usuario, empresa, Guid.NewGuid(), cliente, cancellationToken);
        if (tuvoSesiones && !navegadorConocido)
        {
            await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.NuevoInicioSesion, ahora, cancellationToken);
        }
        else
        {
            await avisos.RegistrarAsync(usuario, AccionesAuditoria.SesionIniciada, ahora, cancellationToken: cancellationToken);
        }

        return sesion;
    }

    /// <summary>Valida el código TOTP y guarda el intervalo usado para que no pueda repetirse.</summary>
    private async Task<bool> ValidarTotpAsync(Usuario usuario, string codigo, DateTime ahora, CancellationToken cancellationToken)
    {
        if (usuario.SecretoTotpProtegido is null)
        {
            return false;
        }

        var secreto = protector.Desproteger(usuario.SecretoTotpProtegido);
        if (!Totp.IntentarValidar(secreto, CodigosVerificacion.Normalizar(codigo), ahora, usuario.UltimoIntervaloTotpAceptado, out var intervalo))
        {
            return false;
        }

        return await usuarios.ConsumirIntervaloTotpAsync(usuario, intervalo, cancellationToken);
    }

    /// <summary>Consume un código de recuperación MFA del usuario si coincide con uno disponible.</summary>
    private async Task<bool> UsarCodigoRecuperacionAsync(Usuario usuario, string codigo, DateTime ahora, CancellationToken cancellationToken)
    {
        var hash = CodigosRecuperacion.Hash(codigo);
        if (!await seguridad.ConsumirCodigoRecuperacionAsync(usuario.Id, hash, ahora, cancellationToken))
        {
            return false;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Usuario {UsuarioId} inició sesión con un código de recuperación", usuario.IdPublico);
        }
        return true;
    }

    /// <summary>Reinicia la escalada después de un período limpio de intentos fallidos.</summary>
    private void ReiniciarEscaladaSiCorresponde(Usuario usuario, DateTime ahora)
    {
        if (usuario.UltimoIntentoFallido is { } ultimoIntento && ahora >= ultimoIntento.AddHours(seguridadCuenta.HorasSinFallosParaReiniciar))
        {
            ReiniciarEstadoBloqueo(usuario);
        }
    }

    /// <summary>Elimina errores y bloqueos después de autenticar o recuperar la cuenta correctamente.</summary>
    private static void ReiniciarEstadoBloqueo(Usuario usuario)
    {
        usuario.IntentosFallidos = 0;
        usuario.BloqueosConsecutivos = 0;
        usuario.UltimoIntentoFallido = null;
        usuario.BloqueadoHasta = null;
    }

    /// <summary>Obtiene un token de confirmación vigente y evita aceptar valores vacíos.</summary>
    private async Task<Usuario> BuscarTokenConfirmacionAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var usuario = await usuarios.ObtenerPorHashConfirmacionCorreoAsync(TokensUnSoloUso.Hash(token), cancellationToken);

        return usuario is { Activo: true, TokenConfirmacionCorreoExpira: { } expira } && expira > Ahora() ? usuario : null;
    }

    /// <summary>Obtiene un token de recuperación vigente y evita aceptar valores vacíos.</summary>
    private async Task<Usuario> BuscarTokenRecuperacionAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var usuario = await usuarios.ObtenerPorHashRecuperacionClaveAsync(TokensUnSoloUso.Hash(token), cancellationToken);

        return usuario is { Activo: true, TokenRecuperacionClaveExpira: { } expira } && expira > Ahora() ? usuario : null;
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
            new UsuarioSesion(usuario.IdPublico, usuario.Nombres, usuario.ApellidoPaterno, usuario.ApellidoMaterno, usuario.Correo, usuario.CorreoConfirmado, usuario.DebeCambiarClave),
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
        if (texto is null || texto.Length <= maximo)
        {
            return texto;
        }

        return texto[..maximo];
    }

    /// <summary>
    /// Hash de una contraseña cualquiera, para igualar el tiempo de respuesta cuando el correo no existe.
    /// </summary>
    private Lazy<string> HashDeRelleno
    {
        get
        {
            return field ??= new Lazy<string>(() => hasher.Generar(Guid.NewGuid().ToString()));
        }
    }
}