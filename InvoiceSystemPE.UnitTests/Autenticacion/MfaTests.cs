using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using System.Text;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

/// <summary>
/// Verificación en dos pasos: TOTP (RFC 6238), códigos de recuperación, configuración, inicio de sesión con desafío y
/// recuperación de la contraseña con código por correo.
/// </summary>
[TestFixture]
public class MfaTests
{
    private const string Clave = "Factura2027";
    private const string Correo = "mfa@ejemplo.pe";
    private static readonly ClienteSesion Navegador = new("127.0.0.1", "Pruebas");

    /// <summary>Semilla del RFC 6238 (SHA1, "12345678901234567890") en Base32.</summary>
    private const string SemillaRfc = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    private RelojFijo _reloj;
    private RepositorioEnMemoria _repo;
    private SeguridadEnMemoria _seguridad;
    private CorreoFalso _correo;
    private AutenticacionService _autenticacion;
    private SeguridadCuentaService _mfa;
    private AuditoriaEnMemoria _auditoria;
    private VerificacionSimulada _verificacion;
    private Usuario _usuario;
    /// <summary>
    /// Campo que falla cuando falta la contraseña actual.
    /// </summary>
    private static readonly string[] ErrorClaveActual = ["claveActual"];

    /// <summary>
    /// Campo que falla cuando el código falta o es incorrecto.
    /// </summary>
    private static readonly string[] ErrorCodigo = ["codigo"];

    /// <summary>Prepara una cuenta registrada, sin MFA.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new RepositorioEnMemoria();
        _seguridad = new SeguridadEnMemoria();
        _correo = new CorreoFalso();
        _auditoria = new AuditoriaEnMemoria();
        _verificacion = new VerificacionSimulada();
        var opcionesMfa = new OpcionesMfa { Emisor = "InvoiceSystem", MinutosDesafio = 5, IntentosDesafio = 3, MinutosConfiguracion = 15, CantidadCodigosRecuperacion = 10 };
        var seguridadCuenta = new OpcionesSeguridadCuenta
        {
            IntentosAntesDeBloquear = 5,
            MinutosBloqueoInicial = 15,
            MinutosBloqueoIntermedio = 60,
            MinutosBloqueoMaximo = 1440,
            BloqueosAntesDeMaximo = 3,
            HorasSinFallosParaReiniciar = 24
        };
        _autenticacion = Fabrica.Autenticacion(_repo, new EmisorFalso(_reloj), _correo, _seguridad,
            new OpcionesCorreo { MinutosVigenciaCodigo = 15, IntentosCodigo = 3 }, opcionesMfa, seguridadCuenta, new OpcionesSesion { SesionUnica = true }, _reloj, _auditoria, _verificacion);
        _mfa = Fabrica.SeguridadCuenta(_repo, _seguridad, _correo, opcionesMfa, _reloj, _auditoria, _verificacion);
        await _autenticacion.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gómez", "Prado", Correo, Clave));
        _usuario = _repo.Usuarios.Single();
        // El registro envía el código de confirmación del correo; estas pruebas parten sin códigos ni envíos.
        _seguridad.Codigos.Clear();
        _correo.Enviados.Clear();
        _usuario.EnviosCorreo = 0;
        _usuario.EnviosCorreoDesde = null;
    }

    /// <summary>Vectores oficiales del RFC 6238 (SHA1), recortados a los 6 dígitos que usan las aplicaciones.</summary>
    [TestCase(59L, "287082")]
    [TestCase(1111111109L, "081804")]
    [TestCase(1234567890L, "005924")]
    [TestCase(2000000000L, "279037")]
    public void Totp_cumple_los_vectores_del_rfc_6238(long segundos, string esperado)
    {
        var instante = DateTimeOffset.FromUnixTimeSeconds(segundos).UtcDateTime;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Totp.CalcularCodigo(SemillaRfc, instante), Is.EqualTo(esperado));
            Assert.That(Totp.IntentarValidar(SemillaRfc, esperado, instante, null, out _), Is.True);
        }
    }

    /// <summary>Acepta un intervalo de desfase, pero no dos, y nunca el mismo intervalo dos veces.</summary>
    [Test]
    public void Totp_tolera_un_intervalo_y_no_acepta_reutilizar_el_mismo()
    {
        var ahora = _reloj.Ahora;
        var codigo = Totp.CalcularCodigo(SemillaRfc, ahora);
        var anterior = Totp.CalcularCodigo(SemillaRfc, ahora.AddSeconds(-30));
        var muyAntiguo = Totp.CalcularCodigo(SemillaRfc, ahora.AddSeconds(-90));

        var primero = Totp.IntentarValidar(SemillaRfc, codigo, ahora, null, out var intervalo);
        var repetido = Totp.IntentarValidar(SemillaRfc, codigo, ahora, intervalo, out _);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primero, Is.True);
            Assert.That(repetido, Is.False, "El mismo código no se acepta dos veces.");
            Assert.That(Totp.IntentarValidar(SemillaRfc, anterior, ahora, null, out _), Is.True);
            Assert.That(Totp.IntentarValidar(SemillaRfc, muyAntiguo, ahora, null, out _), Is.False);
            Assert.That(Totp.IntentarValidar(SemillaRfc, "12345", ahora, null, out _), Is.False);
            Assert.That(Totp.IntentarValidar(SemillaRfc, "abcdef", ahora, null, out _), Is.False);
        }
    }

    /// <summary>La semilla es Base32 de 160 bits y la URI la entienden Microsoft y Google Authenticator.</summary>
    [Test]
    public void Totp_crea_semilla_aleatoria_y_uri_estandar()
    {
        var secreto = Totp.CrearSecreto();
        var uri = Totp.CrearUriProvisionamiento("InvoiceSystem", "mfa@ejemplo.pe", secreto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(secreto, Has.Length.EqualTo(32).And.Match("^[A-Z2-7]+$"));
            Assert.That(Totp.CrearSecreto(), Is.Not.EqualTo(secreto));
            Assert.That(uri, Does.StartWith("otpauth://totp/InvoiceSystem%3Amfa%40ejemplo.pe?"));
            Assert.That(uri, Does.Contain($"secret={secreto}").And.Contain("issuer=InvoiceSystem").And.Contain("digits=6").And.Contain("period=30"));
        }
    }

    /// <summary>Los códigos de recuperación son únicos, legibles y se guardan solo como hash normalizado.</summary>
    [Test]
    public void Codigos_de_recuperacion_unicos_con_formato_y_hash_normalizado()
    {
        var codigos = CodigosRecuperacion.Generar(10);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codigos, Has.Count.EqualTo(10).And.Unique);
            Assert.That(codigos, Has.All.Match("^[A-HJ-NP-Z2-9]{5}-[A-HJ-NP-Z2-9]{5}$"));
            Assert.That(codigos.All(CodigosRecuperacion.TieneFormato), Is.True);
            Assert.That(CodigosRecuperacion.Hash(codigos[0]), Has.Length.EqualTo(64).And.Not.Contain(codigos[0]));
            Assert.That(CodigosRecuperacion.Hash(codigos[0].ToLowerInvariant().Replace("-", " ")), Is.EqualTo(CodigosRecuperacion.Hash(codigos[0])));
            Assert.That(CodigosRecuperacion.TieneFormato("123456"), Is.False);
        }
    }

    /// <summary>Activar: QR con clave protegida, el primer código confirma y se entregan los códigos una sola vez.</summary>
    [Test]
    public async Task Activar_mfa_exige_un_primer_codigo_valido_y_guarda_solo_datos_protegidos()
    {
        var configuracion = (await _mfa.IniciarConfiguracionAsync(_usuario.IdPublico)).Value;
        var secreto = configuracion.ClaveManual.Replace(" ", "");
        var incorrecto = await _mfa.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa("000000"));
        var sinActivar = _usuario.MfaHabilitado;
        var confirmado = await _mfa.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa(Totp.CalcularCodigo(secreto, _reloj.Ahora)));
        var estado = (await _mfa.ObtenerEstadoAsync(_usuario.IdPublico)).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(configuracion.UriOtpauth, Does.Contain($"secret={secreto}"));
            Assert.That(configuracion.QrPng, Does.StartWith("data:image/png;base64,"));
            Assert.That(incorrecto.FailureType, Is.EqualTo(ErrorType.Invalid));
            Assert.That(sinActivar, Is.False);
            Assert.That(confirmado.Status, Is.True);
            Assert.That(confirmado.Value.Codigos, Has.Count.EqualTo(10));
            Assert.That(_usuario.MfaHabilitado, Is.True);
            Assert.That(_usuario.SecretoTotpProtegido, Is.Not.Null.And.Not.Contain(secreto));
            Assert.That(_usuario.SecretoTotpPendienteProtegido, Is.Null);
            Assert.That(_seguridad.CodigosRecuperacion.Select(c => c.HashCodigo), Is.EquivalentTo(confirmado.Value.Codigos.Select(CodigosRecuperacion.Hash)));
            Assert.That(estado.MfaHabilitado, Is.True);
            Assert.That(estado.CodigosRecuperacionDisponibles, Is.EqualTo(10));
            Assert.That(estado.CanalesTelefono, Is.Empty);
        }
    }

    /// <summary>El QR vence: confirmar fuera de plazo pide empezar de nuevo.</summary>
    [Test]
    public async Task Confirmar_con_el_qr_vencido_no_activa_mfa()
    {
        var configuracion = (await _mfa.IniciarConfiguracionAsync(_usuario.IdPublico)).Value;
        _reloj.Ahora = _reloj.Ahora.AddMinutes(16);

        var resultado = await _mfa.ConfirmarConfiguracionAsync(_usuario.IdPublico,
            new SolicitudCodigoMfa(Totp.CalcularCodigo(configuracion.ClaveManual.Replace(" ", ""), _reloj.Ahora)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.FailureType, Is.EqualTo(ErrorType.Conflict));
            Assert.That(_usuario.MfaHabilitado, Is.False);
        }
    }

    /// <summary>Regenerar invalida los códigos anteriores y no acepta el mismo TOTP dos veces.</summary>
    [Test]
    public async Task Regenerar_codigos_reemplaza_los_anteriores_y_no_reutiliza_el_totp()
    {
        var (secreto, anteriores) = await ActivarAsync();
        _reloj.Ahora = _reloj.Ahora.AddSeconds(60);
        var codigo = Totp.CalcularCodigo(secreto, _reloj.Ahora);

        var nuevos = await _mfa.RegenerarCodigosAsync(_usuario.IdPublico, new SolicitudCodigoMfa(codigo));
        var repetido = await _mfa.RegenerarCodigosAsync(_usuario.IdPublico, new SolicitudCodigoMfa(codigo));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nuevos.Status, Is.True);
            Assert.That(nuevos.Value.Codigos, Is.Not.EquivalentTo(anteriores));
            Assert.That(_seguridad.CodigosRecuperacion.Select(c => c.HashCodigo), Is.EquivalentTo(nuevos.Value.Codigos.Select(CodigosRecuperacion.Hash)));
            Assert.That(repetido.FailureType, Is.EqualTo(ErrorType.Invalid));
        }
    }

    /// <summary>Desactivar pide la contraseña y un código; borra la semilla y los códigos.</summary>
    [Test]
    public async Task Desactivar_exige_contrasena_y_codigo()
    {
        var (_, codigos) = await ActivarAsync();

        var sinClave = await _mfa.DesactivarAsync(_usuario.IdPublico, new SolicitudDesactivarMfa("otra", codigos[0]));
        var sinCodigo = await _mfa.DesactivarAsync(_usuario.IdPublico, new SolicitudDesactivarMfa(Clave, "AAAAA-AAAAA"));
        var desactivado = await _mfa.DesactivarAsync(_usuario.IdPublico, new SolicitudDesactivarMfa(Clave, codigos[0]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinClave.FieldErrors.Keys, Is.EquivalentTo(ErrorClaveActual));
            Assert.That(sinCodigo.FieldErrors.Keys, Is.EquivalentTo(ErrorCodigo));
            Assert.That(desactivado.Status, Is.True);
            Assert.That(_usuario.MfaHabilitado, Is.False);
            Assert.That(_usuario.SecretoTotpProtegido, Is.Null);
            Assert.That(_seguridad.CodigosRecuperacion, Is.Empty);
        }
    }

    /// <summary>Con MFA, la contraseña correcta solo entrega un desafío: ni sesión ni token.</summary>
    [Test]
    public async Task Iniciar_sesion_con_mfa_entrega_un_desafio_sin_sesion()
    {
        var (secreto, _) = await ActivarAsync();
        _reloj.Ahora = _reloj.Ahora.AddSeconds(60);

        var paso1 = await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Navegador);
        var tokensTrasPaso1 = _repo.Tokens.Count;
        var paso2 = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(paso1.Challenge.Desafio, Totp.CalcularCodigo(secreto, _reloj.Ahora)), Navegador);
        var reuso = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(paso1.Challenge.Desafio, Totp.CalcularCodigo(secreto, _reloj.Ahora)), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(paso1.Challenge, Is.Not.Null);
            Assert.That(paso1.Value, Is.Null);
            Assert.That(paso1.Challenge.Expira, Is.EqualTo(_reloj.Ahora.AddMinutes(5)));
            Assert.That(tokensTrasPaso1, Is.Zero);
            Assert.That(paso2.Status, Is.True);
            Assert.That(paso2.Value.AccessToken, Is.Not.Empty);
            Assert.That(_repo.Tokens, Has.Count.EqualTo(1));
            Assert.That(reuso.AuthenticationError, Is.EqualTo(ErrorAutenticacion.DesafioVencido), "El desafío se consume al usarlo.");
        }
    }

    /// <summary>Un código de recuperación abre la sesión una sola vez.</summary>
    [Test]
    public async Task Un_codigo_de_recuperacion_sirve_una_sola_vez()
    {
        var (_, codigos) = await ActivarAsync();

        var primero = await DesafioAsync();
        var conCodigo = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(primero, codigos[3].ToLowerInvariant()), Navegador);
        var segundo = await DesafioAsync();
        var repetido = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(segundo, codigos[3]), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(conCodigo.Status, Is.True);
            Assert.That(repetido.AuthenticationError, Is.EqualTo(ErrorAutenticacion.SegundoFactorInvalido));
            Assert.That(_seguridad.CodigosRecuperacion.Count(c => c.UsadoEl == null), Is.EqualTo(9));
        }
    }

    /// <summary>El desafío admite pocos intentos, vence y los fallos cuentan para el bloqueo progresivo.</summary>
    [Test]
    public async Task El_desafio_limita_intentos_vence_y_suma_al_bloqueo()
    {
        var (secreto, _) = await ActivarAsync();
        var desafio = await DesafioAsync();
        var fallos = new List<ApiResponse<Sesion>>();
        for (var i = 0; i < 3; i++)
        {
            fallos.Add(await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(desafio, "000000"), Navegador));
        }

        _reloj.Ahora = _reloj.Ahora.AddSeconds(60);
        var agotado = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(desafio, Totp.CalcularCodigo(secreto, _reloj.Ahora)), Navegador);
        var vencido = await DesafioAsync();
        _reloj.Ahora = _reloj.Ahora.AddMinutes(6);
        var tarde = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(vencido, Totp.CalcularCodigo(secreto, _reloj.Ahora)), Navegador);
        var inexistente = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(Guid.NewGuid(), "123456"), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fallos.Select(f => f.AuthenticationError), Has.All.EqualTo(ErrorAutenticacion.SegundoFactorInvalido));
            Assert.That(_usuario.IntentosFallidos, Is.EqualTo(3));
            Assert.That(agotado.AuthenticationError, Is.EqualTo(ErrorAutenticacion.DesafioVencido));
            Assert.That(tarde.AuthenticationError, Is.EqualTo(ErrorAutenticacion.DesafioVencido));
            Assert.That(inexistente.AuthenticationError, Is.EqualTo(ErrorAutenticacion.DesafioVencido));
            Assert.That(_repo.Tokens, Is.Empty);
        }
    }

    /// <summary>Cinco fallos del segundo factor bloquean la cuenta igual que cinco contraseñas incorrectas.</summary>
    [Test]
    public async Task Fallos_del_segundo_factor_bloquean_la_cuenta()
    {
        var (secreto, _) = await ActivarAsync();
        ApiResponse<Sesion> ultimo = null;
        for (var i = 0; i < 5; i++)
        {
            ultimo = await _autenticacion.VerificarSegundoFactorAsync(new SolicitudSegundoFactor(await DesafioAsync(), "000000"), Navegador);
        }

        _reloj.Ahora = _reloj.Ahora.AddSeconds(60);
        var conCodigoCorrecto = await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ultimo.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(_usuario.BloqueadoHasta, Is.Not.Null);
            Assert.That(conCodigoCorrecto.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(conCodigoCorrecto.Challenge, Is.Null);
            Assert.That(secreto, Is.Not.Empty);
        }
    }

    /// <summary>Recuperar con código por correo: solo hash, intentos limitados y cambio de contraseña con MFA intacto.</summary>
    [Test]
    public async Task Recuperar_con_codigo_por_correo()
    {
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        var codigo = _correo.CodigoRecuperacion;
        var guardado = _seguridad.Codigos.Single();

        var incorrecto = await _autenticacion.RestablecerClaveConCodigoAsync(Correo, Otro(codigo), "NuevaClave2027");
        var correcto = await _autenticacion.RestablecerClaveConCodigoAsync(Correo, codigo, "NuevaClave2027");
        var repetido = await _autenticacion.RestablecerClaveConCodigoAsync(Correo, codigo, "OtraClave2027");
        var otroCorreo = await _autenticacion.RestablecerClaveConCodigoAsync("nadie@ejemplo.pe", codigo, "OtraClave2027");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codigo, Has.Length.EqualTo(6).And.Match("^[0-9]{6}$"));
            Assert.That(guardado.HashCodigo, Is.Not.EqualTo(codigo));
            Assert.That(guardado.Expira, Is.EqualTo(_reloj.Ahora.AddMinutes(15)));
            Assert.That(incorrecto.FieldErrors.Keys, Is.EquivalentTo(ErrorCodigo));
            Assert.That(correcto.Status, Is.True);
            Assert.That(_usuario.PasswordHash, Is.EqualTo("hash:NuevaClave2027"));
            Assert.That(repetido.Status, Is.False);
            Assert.That(otroCorreo.Message, Is.EqualTo(repetido.Message), "El mensaje no revela si el correo existe.");
        }
    }

    /// <summary>Tras los intentos permitidos, el código deja de servir aunque luego se escriba bien.</summary>
    [Test]
    public async Task El_codigo_por_correo_se_anula_tras_los_intentos_y_un_nuevo_envio_anula_el_anterior()
    {
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        var primero = _correo.CodigoRecuperacion;
        for (var i = 0; i < 3; i++)
        {
            await _autenticacion.RestablecerClaveConCodigoAsync(Correo, Otro(primero), "NuevaClave2027");
        }

        var agotado = await _autenticacion.RestablecerClaveConCodigoAsync(Correo, primero, "NuevaClave2027");
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);
        var vigentes = _seguridad.Codigos.Count(c => c.ConsumidoEl == null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(agotado.Status, Is.False);
            Assert.That(vigentes, Is.EqualTo(1));
            Assert.That(_usuario.PasswordHash, Is.EqualTo("hash:" + Clave));
        }
    }

    /// <summary>Sin proveedor de correo no se genera ni guarda código.</summary>
    [Test]
    public async Task Sin_proveedor_de_correo_no_se_genera_codigo()
    {
        _correo.Disponible = false;

        await _autenticacion.SolicitarCodigoRecuperacionAsync(Correo);

        Assert.That(_seguridad.Codigos, Is.Empty);
    }

    /// <summary>Activa MFA para el usuario de prueba y devuelve su semilla y los códigos de recuperación.</summary>
    private async Task<(string Secreto, IReadOnlyList<string> Codigos)> ActivarAsync()
    {
        var configuracion = (await _mfa.IniciarConfiguracionAsync(_usuario.IdPublico)).Value;
        var secreto = configuracion.ClaveManual.Replace(" ", "");
        var codigos = (await _mfa.ConfirmarConfiguracionAsync(_usuario.IdPublico, new SolicitudCodigoMfa(Totp.CalcularCodigo(secreto, _reloj.Ahora)))).Value.Codigos;

        return (secreto, codigos);
    }

    /// <summary>Inicia sesión con la contraseña y devuelve el desafío del segundo paso.</summary>
    private async Task<Guid> DesafioAsync()
    {
        return (await _autenticacion.IniciarSesionAsync(new SolicitudInicioSesion(Correo, Clave), Navegador)).Challenge.Desafio;
    }

    /// <summary>Un código de 6 dígitos distinto del dado.</summary>
    private static string Otro(string codigo)
    {
        var texto = new StringBuilder(codigo);
        texto[0] = codigo[0] == '9' ? '0' : (char)(codigo[0] + 1);
        return texto.ToString();
    }
}