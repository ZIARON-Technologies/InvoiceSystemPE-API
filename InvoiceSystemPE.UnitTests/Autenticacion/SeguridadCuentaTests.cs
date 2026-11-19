using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

/// <summary>
/// Etapa 6: confirmación del correo con código, límite de correos por cuenta, reautenticación para acciones críticas,
/// avisos y actividad de seguridad, y verificación del celular como respaldo.
/// </summary>
[TestFixture]
public class SeguridadCuentaTests
{
    private const string Clave = "Factura2027";
    private const string Correo = "cuenta@ejemplo.pe";
    private static readonly ClienteSesion Chrome = new("127.0.0.1", "Mozilla/5.0 (Windows NT 10.0) Chrome/130.0");
    private static readonly ClienteSesion Firefox = new("10.0.0.9", "Mozilla/5.0 (X11; Linux) Firefox/131.0");

    private RelojFijo _reloj = null!;
    private RepositorioEnMemoria _repo = null!;
    private SeguridadEnMemoria _seguridad = null!;
    private CorreoFalso _correo = null!;
    private AuditoriaEnMemoria _auditoria = null!;
    private VerificacionSimulada _verificacion = null!;
    private EmisorFalso _emisor = null!;
    private AutenticacionService _autenticacion = null!;
    private SeguridadCuentaService _cuenta = null!;
    private Usuario _usuario = null!;

    /// <summary>Cuenta registrada con un celular en el perfil.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new RepositorioEnMemoria();
        _seguridad = new SeguridadEnMemoria();
        _correo = new CorreoFalso();
        _auditoria = new AuditoriaEnMemoria();
        _verificacion = new VerificacionSimulada();
        _emisor = new EmisorFalso(_reloj);
        var mfa = new OpcionesMfa { Emisor = "InvoiceSystem", MinutosDesafio = 5, IntentosDesafio = 3, MinutosConfiguracion = 15, CantidadCodigosRecuperacion = 10 };
        var bloqueo = new OpcionesSeguridadCuenta
        {
            IntentosAntesDeBloquear = 5,
            MinutosBloqueoInicial = 15,
            MinutosBloqueoIntermedio = 60,
            MinutosBloqueoMaximo = 1440,
            BloqueosAntesDeMaximo = 3,
            HorasSinFallosParaReiniciar = 24
        };
        _autenticacion = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad,
            new OpcionesCorreo { MinutosVigenciaCodigo = 15, IntentosCodigo = 3, EnviosPorHora = 3 }, mfa, bloqueo, new OpcionesSesion { SesionUnica = true }, _reloj, _auditoria, _verificacion);
        _cuenta = Fabrica.SeguridadCuenta(_repo, _seguridad, _correo, mfa, _reloj, _auditoria, _verificacion);
        await _autenticacion.RegistrarAsync(new SolicitudRegistro("Ana", "Torres", Correo, Clave));
        _usuario = _repo.Usuarios.Single();
        _usuario.Telefono = "987 654 321";
        _correo.Enviados.Clear();
        _usuario.EnviosCorreo = 0;
        _usuario.EnviosCorreoDesde = null;
    }

    /// <summary>El correo se confirma con el código; uno equivocado no confirma y el mensaje es neutro.</summary>
    [Test]
    public async Task Confirma_el_correo_con_codigo()
    {
        await _autenticacion.SolicitarCodigoConfirmacionAsync(Correo);
        var codigo = _correo.CodigoConfirmacion;

        var errado = await _autenticacion.ConfirmarCorreoConCodigoAsync(Correo, codigo == "000000" ? "111111" : "000000");
        var inexistente = await _autenticacion.ConfirmarCorreoConCodigoAsync("nadie@ejemplo.pe", codigo);
        var correcto = await _autenticacion.ConfirmarCorreoConCodigoAsync(Correo, codigo);

        Assert.Multiple(() =>
        {
            Assert.That(codigo, Does.Match("^[0-9]{6}$"));
            Assert.That(errado.Errores["codigo"], Is.EqualTo(inexistente.Errores["codigo"]), "No revela si el correo existe.");
            Assert.That(correcto.Exito, Is.True);
            Assert.That(_usuario.CorreoConfirmado, Is.True);
            Assert.That(_seguridad.Codigos.All(c => c.ConsumidoEl != null), Is.True);
            Assert.That(_auditoria.Registros.Select(a => a.Accion), Does.Contain(AccionesAuditoria.CorreoConfirmado));
        });
    }

    /// <summary>Una cuenta confirmada no recibe más códigos de confirmación.</summary>
    [Test]
    public async Task No_envia_codigo_de_confirmacion_si_ya_esta_confirmado()
    {
        _usuario.CorreoConfirmado = true;

        await _autenticacion.SolicitarCodigoConfirmacionAsync(Correo);

        Assert.That(_correo.Enviados, Is.Empty);
    }

    /// <summary>Cada cuenta tiene un máximo de correos por hora (enlaces y códigos); la ventana se renueva.</summary>
    [Test]
    public async Task Limita_los_correos_por_cuenta_y_hora()
    {
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        await _autenticacion.SolicitarRecuperacionAsync(Correo);
        await _autenticacion.SolicitarCodigoConfirmacionAsync(Correo);
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        var dentroDeLaHora = _correo.Enviados.Count;

        _reloj.Ahora = _reloj.Ahora.AddMinutes(61);
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);

        Assert.Multiple(() =>
        {
            Assert.That(dentroDeLaHora, Is.EqualTo(3));
            Assert.That(_correo.Enviados, Has.Count.EqualTo(4));
        });
    }

    /// <summary>Reautenticarse entrega un token marcado; una contraseña errada no, y suma al bloqueo.</summary>
    [Test]
    public async Task Reautentica_con_la_contrasena()
    {
        var sesion = Guid.NewGuid();

        var errada = await _autenticacion.ReautenticarAsync(_usuario.IdPublico, sesion, null, new SolicitudReautenticacion("otra", null));
        var correcta = await _autenticacion.ReautenticarAsync(_usuario.IdPublico, sesion, null, new SolicitudReautenticacion(Clave, null));

        Assert.Multiple(() =>
        {
            Assert.That(errada.Error, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
            Assert.That(correcta.Exito, Is.True);
            Assert.That(_emisor.UltimaSesion, Is.EqualTo(sesion));
            Assert.That(_emisor.UltimaReautenticacion, Is.EqualTo(_reloj.Ahora));
            Assert.That(_usuario.IntentosFallidos, Is.Zero, "Al acertar se limpian los intentos.");
            Assert.That(_auditoria.Registros.Select(a => a.Accion), Does.Contain(AccionesAuditoria.Reautenticacion));
        });
    }

    /// <summary>Con verificación en dos pasos, la reautenticación también pide el código.</summary>
    [Test]
    public async Task Reautenticar_con_verificacion_pide_el_codigo()
    {
        var configuracion = (await _cuenta.IniciarConfiguracionAsync(_usuario.IdPublico)).Valor;
        var secreto = configuracion.ClaveManual.Replace(" ", "");
        var codigos = (await _cuenta.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa(Totp.CalcularCodigo(secreto, _reloj.Ahora)))).Valor.Codigos;

        var sinCodigo = await _autenticacion.ReautenticarAsync(_usuario.IdPublico, Guid.NewGuid(), null, new SolicitudReautenticacion(Clave, null));
        var conRecuperacion = await _autenticacion.ReautenticarAsync(_usuario.IdPublico, Guid.NewGuid(), null, new SolicitudReautenticacion(Clave, codigos[0]));

        Assert.Multiple(() =>
        {
            Assert.That(sinCodigo.Error, Is.EqualTo(ErrorAutenticacion.SegundoFactorInvalido));
            Assert.That(conRecuperacion.Exito, Is.True);
        });
    }

    /// <summary>Los cambios de seguridad se avisan por correo y quedan en la actividad de la cuenta.</summary>
    [Test]
    public async Task Avisa_los_cambios_y_registra_la_actividad()
    {
        await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Chrome);
        await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, "errada"), Firefox);
        await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Firefox);
        _reloj.Ahora = _reloj.Ahora.AddMinutes(1);
        var configuracion = (await _cuenta.IniciarConfiguracionAsync(_usuario.IdPublico)).Valor;
        await _cuenta.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa(Totp.CalcularCodigo(configuracion.ClaveManual.Replace(" ", ""), _reloj.Ahora)));

        var avisos = _correo.Enviados.OfType<CorreoAvisoSeguridad>().Select(a => a.Tipo).ToList();
        var actividad = (await _cuenta.ActividadAsync(_usuario.IdPublico)).Valor;

        Assert.Multiple(() =>
        {
            Assert.That(avisos, Is.EqualTo(new[] { TipoAvisoSeguridad.NuevoInicioSesion, TipoAvisoSeguridad.VerificacionDosPasosActivada }),
                "El primer inicio no avisa; el de un navegador nuevo y la activación, sí.");
            Assert.That(actividad.Select(e => e.Descripcion), Does.Contain("Contraseña incorrecta al iniciar sesión"));
            Assert.That(actividad.First().Accion, Is.EqualTo(AccionesAuditoria.VerificacionActivada));
            Assert.That(actividad.Where(e => e.Alerta).Select(e => e.Accion), Is.EquivalentTo(new[] { AccionesAuditoria.IntentoFallido, AccionesAuditoria.SesionNuevoEquipo }));
        });
    }

    /// <summary>El bloqueo por intentos fallidos se avisa por correo.</summary>
    [Test]
    public async Task Avisa_el_bloqueo_de_la_cuenta()
    {
        for (var i = 0; i < 5; i++)
        {
            await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, "errada"), Chrome);
        }

        Assert.That(_correo.Enviados.OfType<CorreoAvisoSeguridad>().Select(a => a.Tipo), Is.EqualTo(new[] { TipoAvisoSeguridad.CuentaBloqueada }));
    }

    /// <summary>Sin proveedor, verificar el celular no está disponible y no se envía nada.</summary>
    [Test]
    public async Task Sin_proveedor_no_se_verifica_el_celular()
    {
        var estado = (await _cuenta.ObtenerEstadoAsync(_usuario.IdPublico)).Valor;
        var envio = await _cuenta.EnviarCodigoTelefonoAsync(_usuario.IdPublico, new SolicitudCodigoTelefono(CanalVerificacion.Sms));

        Assert.Multiple(() =>
        {
            Assert.That(estado.CanalesTelefono, Is.Empty);
            Assert.That(estado.TelefonoEnmascarado, Is.EqualTo("••• ••• 321"));
            Assert.That(envio.Error, Is.EqualTo(TipoError.Conflicto));
            Assert.That(_verificacion.Envios, Is.Empty);
        });
    }

    /// <summary>Con proveedor, el celular se verifica con el código y queda como respaldo del segundo paso.</summary>
    [Test]
    public async Task Verifica_el_celular_y_sirve_de_respaldo_al_iniciar_sesion()
    {
        _verificacion.Habilitado = true;
        var canales = (await _cuenta.ObtenerEstadoAsync(_usuario.IdPublico)).Valor.CanalesTelefono;
        var porWhatsApp = await _cuenta.EnviarCodigoTelefonoAsync(_usuario.IdPublico, new SolicitudCodigoTelefono(CanalVerificacion.WhatsApp));
        var envio = await _cuenta.EnviarCodigoTelefonoAsync(_usuario.IdPublico, new SolicitudCodigoTelefono(CanalVerificacion.Llamada));
        var errado = await _cuenta.VerificarTelefonoAsync(_usuario.IdPublico, new SolicitudCodigoMfa("111111"));
        var verificado = await _cuenta.VerificarTelefonoAsync(_usuario.IdPublico, new SolicitudCodigoMfa(VerificacionSimulada.CodigoValido));

        var configuracion = (await _cuenta.IniciarConfiguracionAsync(_usuario.IdPublico)).Valor;
        await _cuenta.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa(Totp.CalcularCodigo(configuracion.ClaveManual.Replace(" ", ""), _reloj.Ahora)));
        var paso1 = await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Chrome);
        var sinPedir = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(paso1.Desafio.Desafio, VerificacionSimulada.CodigoValido), Chrome);
        var paso1b = await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Chrome);
        var pedido = await _autenticacion.EnviarCodigoTelefonoDesafioAsync(new SolicitudCodigoTelefonoDesafio(paso1b.Desafio.Desafio, CanalVerificacion.Sms));
        var segundoPedido = await _autenticacion.EnviarCodigoTelefonoDesafioAsync(new SolicitudCodigoTelefonoDesafio(paso1b.Desafio.Desafio, CanalVerificacion.Sms));
        var conCelular = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(paso1b.Desafio.Desafio, VerificacionSimulada.CodigoValido), Chrome);

        Assert.Multiple(() =>
        {
            Assert.That(canales, Is.EqualTo(new[] { CanalVerificacion.Sms, CanalVerificacion.Llamada }));
            Assert.That(porWhatsApp.Error, Is.EqualTo(TipoError.Conflicto));
            Assert.That(envio.Valor, Is.EqualTo("••• ••• 321"));
            Assert.That(_verificacion.Envios[0], Is.EqualTo(("+51987654321", CanalVerificacion.Llamada)));
            Assert.That(errado.Exito, Is.False);
            Assert.That(verificado.Exito, Is.True);
            Assert.That(_usuario.TelefonoVerificado, Is.True);
            Assert.That(paso1.Desafio.TelefonoEnmascarado, Is.EqualTo("••• ••• 321"));
            Assert.That(sinPedir.Error, Is.EqualTo(ErrorAutenticacion.SegundoFactorInvalido), "Sin pedir el código al celular, ese código no sirve.");
            Assert.That(pedido.Exito, Is.True);
            Assert.That(segundoPedido.Error, Is.EqualTo(ErrorAutenticacion.DesafioVencido), "Un solo envío por desafío.");
            Assert.That(conCelular.Exito, Is.True);
        });
    }

    /// <summary>Con la demo deshabilitada (lo normal fuera de desarrollo), no se crea ninguna cuenta.</summary>
    [Test]
    public async Task La_demo_deshabilitada_no_crea_cuentas()
    {
        var resultado = await _autenticacion.IniciarDemoAsync(Chrome);

        Assert.Multiple(() =>
        {
            Assert.That(resultado.Error, Is.EqualTo(TipoError.NoEncontrado));
            Assert.That(_repo.Usuarios, Has.Count.EqualTo(1));
        });
    }

    /// <summary>Formato E.164 de los celulares y versión enmascarada.</summary>
    [TestCase("987 654 321", "+51987654321")]
    [TestCase("51987654321", "+51987654321")]
    [TestCase("+51 987-654-321", "+51987654321")]
    [TestCase("+1 (415) 555-2671", "+14155552671")]
    [TestCase("01 4567890", null)]
    [TestCase("12345", null)]
    [TestCase(null, null)]
    public void Convierte_el_celular_a_e164(string telefono, string esperado)
    {
        Assert.That(Telefonos.AE164(telefono), Is.EqualTo(esperado));
    }
}