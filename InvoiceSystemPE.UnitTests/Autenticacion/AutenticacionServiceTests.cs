using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

[TestFixture]
public class AutenticacionServiceTests
{

    /// <summary>
    /// Almacena el estado asociado a Navegador.
    /// </summary>
    private static readonly ClienteSesion Navegador = new("127.0.0.1", "Pruebas");

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Clave = "Factura2027";

    /// <summary>
    /// Almacena el estado asociado a _reloj.
    /// </summary>
    private RelojFijo _reloj;

    /// <summary>
    /// Almacena el estado asociado a _repo.
    /// </summary>
    private RepositorioEnMemoria _repo;

    /// <summary>
    /// Almacena el estado asociado a _emisor.
    /// </summary>
    private EmisorFalso _emisor;

    private CorreoFalso _correo;

    /// <summary>Desafíos MFA y códigos en memoria.</summary>
    private SeguridadEnMemoria _seguridad;

    /// <summary>
    /// Almacena el estado asociado a _servicio.
    /// </summary>
    private AutenticacionService _servicio;
    /// <summary>
    /// Perfiles que se crean con una cuenta nueva.
    /// </summary>
    private static readonly string[] PerfilesIniciales = ["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"];

    /// <summary>
    /// Campos obligatorios del registro.
    /// </summary>
    private static readonly string[] CamposObligatoriosRegistro = ["nombres", "apellidoPaterno", "apellidoMaterno", "correo", "clave"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new RepositorioEnMemoria();
        _emisor = new EmisorFalso(_reloj);
        _correo = new CorreoFalso();
        _seguridad = new SeguridadEnMemoria();
        _servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo(), Mfa(), SeguridadCuenta(), new OpcionesSesion { DiasRefresco = 7, SesionUnica = true }, _reloj);
    }

    /// <summary>El registro utiliza los parámetros configurados y el cupo del catálogo.</summary>
    [Test]
    public async Task Registro_usa_plan_y_duracion_configurados()
    {
        var catalogo = new PlanesPruebaEnMemoria { Planes = [new Plan { Id = 17, Codigo = "DEMO", Activo = true, MaxComprobantesMes = 45 }] };
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo(), Mfa(), SeguridadCuenta(), new OpcionesSesion(), _reloj, opcionesPrueba: new OpcionesPrueba { CodigoPlan = "DEMO", DuracionDias = 12 }, planes: catalogo);
        var resultado = await servicio.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gomez", "Prado", "demo@ejemplo.pe", Clave));
        var prueba = _repo.Cuentas.Single().Suscripciones.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(prueba.PlanId, Is.EqualTo(17));
            Assert.That(prueba.LimitePruebaComprobantes, Is.EqualTo(45));
            Assert.That(prueba.FinPrueba, Is.EqualTo(prueba.FechaInicio.AddDays(12)));
        }
    }

    /// <summary>Si falta el plan configurado, el registro no crea una cuenta incompleta.</summary>
    [Test]
    public async Task Registro_rechaza_un_catalogo_sin_plan_de_prueba()
    {
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo(), Mfa(), SeguridadCuenta(), new OpcionesSesion(), _reloj, opcionesPrueba: new OpcionesPrueba { CodigoPlan = "INEXISTENTE", DuracionDias = 12 }, planes: new PlanesPruebaEnMemoria());
        await Assert.ThrowsAsync<InvalidOperationException>(() => servicio.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gomez", "Prado", "demo@ejemplo.pe", Clave)));
        Assert.That(_repo.Cuentas, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<Sesion>> RegistrarAsync(string correo = "  Wilmer@Ejemplo.PE ")
    {
        var registro = await _servicio.RegistrarAsync(new SolicitudRegistro(" Wilmer ", " Gómez ", " Prado ", correo, Clave));
        if (!registro.Status)
        {
            return ApiResponse<Sesion>.AuthenticationFailure(registro.AuthenticationError.Value);
        }

        return await _servicio.IniciarSesionAsync(new SolicitudInicioSesion(correo, Clave), Navegador);
    }

    /// <summary>Opciones de MFA usadas por las pruebas.</summary>
    private static OpcionesMfa Mfa() => new()
    {
        Emisor = "InvoiceSystem",
        MinutosDesafio = 5,
        IntentosDesafio = 3,
        MinutosConfiguracion = 15,
        CantidadCodigosRecuperacion = 10
    };

    /// <summary>Política usada por las pruebas; la aplicación obtiene los mismos valores desde configuración.</summary>
    private static OpcionesSeguridadCuenta SeguridadCuenta()
    {
        return new()
        {
            IntentosAntesDeBloquear = 5,
            MinutosBloqueoInicial = 15,
            MinutosBloqueoIntermedio = 60,
            MinutosBloqueoMaximo = 1440,
            BloqueosAntesDeMaximo = 3,
            HorasSinFallosParaReiniciar = 24
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Registrar_crea_usuario_y_cuenta_sin_abrir_una_sesion()
    {
        var resultado = await _servicio.RegistrarAsync(new SolicitudRegistro(" Wilmer ", " Gómez ", " Prado ", "  Wilmer@Ejemplo.PE ", Clave));

        Assert.That(resultado.Status, Is.True);
        var usuario = _repo.Usuarios.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(usuario.Correo, Is.EqualTo("wilmer@ejemplo.pe"));
            Assert.That(usuario.Nombres, Is.EqualTo("Wilmer"));
            Assert.That(usuario.ApellidoPaterno, Is.EqualTo("Gómez"));
            Assert.That(usuario.ApellidoMaterno, Is.EqualTo("Prado"));
            Assert.That(usuario.PasswordHash, Is.Not.EqualTo(Clave));
            Assert.That(usuario.CorreoConfirmado, Is.False);
            Assert.That(_repo.Cuentas.Single().Nombre, Is.EqualTo("Wilmer Gómez Prado"));
            Assert.That(_repo.Cuentas.Single().Perfiles.Select(p => p.Nombre), Is.EquivalentTo(PerfilesIniciales));
            Assert.That(resultado.Value, Is.Null);
            Assert.That(_repo.Tokens, Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Registrar_rechaza_datos_invalidos_con_errores_por_campo()
    {
        var resultado = await _servicio.RegistrarAsync(new SolicitudRegistro("", "", "", "no-es-correo", "corta"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.AuthenticationError, Is.EqualTo(ErrorAutenticacion.DatosInvalidos));
            Assert.That(resultado.FieldErrors.Keys, Is.EquivalentTo(CamposObligatoriosRegistro));
            Assert.That(_repo.Usuarios, Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Registrar_rechaza_un_correo_ya_registrado_sin_importar_mayusculas()
    {
        await RegistrarAsync("wilmer@ejemplo.pe");

        var resultado = await RegistrarAsync("WILMER@ejemplo.pe");

        Assert.That(resultado.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CorreoRegistrado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_con_una_sola_empresa_entra_con_ella()
    {
        await RegistrarAsync();
        var unica = new AccesoEmpresa(1, Guid.NewGuid(), "20601234565", "Unica S.A.C.", "Emisor", ["comprobantes.ver"]);
        _repo.Accesos.Add((_repo.Usuarios[0].Id, unica, null));

        var resultado = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("WILMER@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Value.Empresa.RazonSocial, Is.EqualTo("Unica S.A.C."));
            Assert.That(resultado.Value.TotalEmpresas, Is.EqualTo(1));
            Assert.That(_emisor.UltimaEmpresa, Is.EqualTo(unica));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_con_varias_empresas_empieza_sin_empresa_para_que_el_usuario_elija()
    {
        await RegistrarAsync();
        var usuarioId = _repo.Usuarios[0].Id;
        _repo.Accesos.Add((usuarioId, new AccesoEmpresa(1, Guid.NewGuid(), "20601234565", "Antigua S.A.C.", "Emisor", ["comprobantes.ver"]), _reloj.Ahora.AddDays(-5)));
        _repo.Accesos.Add((usuarioId, new AccesoEmpresa(2, Guid.NewGuid(), "20512345671", "Reciente S.A.C.", "Administrador", ["comprobantes.ver"]), _reloj.Ahora.AddDays(-1)));

        var resultado = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("WILMER@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.Empresa, Is.Null);
            Assert.That(resultado.Value.TotalEmpresas, Is.EqualTo(2));
            Assert.That(_emisor.UltimaEmpresa, Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Las_empresas_se_listan_por_paginas()
    {
        await RegistrarAsync();
        var usuario = _repo.Usuarios[0];
        for (var i = 1; i <= 3; i++)
        {
            _repo.Accesos.Add((usuario.Id, new AccesoEmpresa(i, Guid.NewGuid(), $"2060123456{i}", $"Empresa {i} S.A.C.", "Emisor", []), _reloj.Ahora.AddDays(-i)));
        }

        var primera = await _servicio.BuscarEmpresasAsync(usuario.IdPublico, null, 2);
        var segunda = await _servicio.BuscarEmpresasAsync(usuario.IdPublico, null, 2, pagina: 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Value.Items.Select(e => e.RazonSocial), Is.EqualTo(["Empresa 1 S.A.C.", "Empresa 2 S.A.C."]));
            Assert.That(segunda.Value.Items.Select(e => e.RazonSocial), Is.EqualTo(["Empresa 3 S.A.C."]));
            Assert.That(segunda.Value.Total, Is.EqualTo(3));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_en_otro_navegador_cierra_la_sesion_anterior_sin_cerrar_la_nueva()
    {
        var primera = (await RegistrarAsync()).Value;
        var sesionPrimera = _emisor.UltimaSesion;

        var segunda = (await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador)).Value;
        var sesionSegunda = _emisor.UltimaSesion;
        var renovarPrimera = await _servicio.RenovarAsync(primera.TokenRefresco, Navegador);
        var renovarSegunda = await _servicio.RenovarAsync(segunda.TokenRefresco, Navegador);
        var primeraVigente = await _repo.SesionVigenteAsync(sesionPrimera, _reloj.Ahora);
        var segundaVigente = await _repo.SesionVigenteAsync(sesionSegunda, _reloj.Ahora);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sesionSegunda, Is.Not.EqualTo(sesionPrimera));
            Assert.That(primeraVigente, Is.False);
            // La primera recibe el aviso (no se toma como robo): la segunda sigue abierta.
            Assert.That(renovarPrimera.AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionReemplazada));
            Assert.That(renovarSegunda.Status, Is.True);
            Assert.That(_emisor.UltimaSesion, Is.EqualTo(sesionSegunda));
            Assert.That(segundaVigente, Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Sin_sesion_unica_se_pueden_tener_varias_sesiones()
    {
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo(), Mfa(), SeguridadCuenta(), new OpcionesSesion { SesionUnica = false }, _reloj);
        var primera = (await RegistrarAsync()).Value;

        await servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);

        Assert.That((await servicio.RenovarAsync(primera.TokenRefresco, Navegador)).Status, Is.True);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Iniciar_sesion_con_correo_inexistente_da_el_mismo_error_que_una_clave_incorrecta()
    {
        await RegistrarAsync();

        var noExiste = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("otro@ejemplo.pe", Clave), Navegador);
        var claveMala = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", "Otra2027"), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(noExiste.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
            Assert.That(claveMala.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta_15_minutos()
    {
        await RegistrarAsync();
        var mala = new SolicitudInicioSesion("wilmer@ejemplo.pe", "Otra2027");
        for (var i = 0; i < 4; i++)
        {
            Assert.That((await _servicio.IniciarSesionAsync(mala, Navegador)).AuthenticationError, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
        }

        var quinto = await _servicio.IniciarSesionAsync(mala, Navegador);
        var conLaClaveCorrecta = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);
        _reloj.Ahora = _reloj.Ahora.AddMinutes(16);
        var despues = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(quinto.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(quinto.LockedUntil, Is.EqualTo(_reloj.Ahora.AddMinutes(-16).AddMinutes(15)));
            Assert.That(conLaClaveCorrecta.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(despues.Status, Is.True);
            Assert.That(_repo.Usuarios[0].IntentosFallidos, Is.Zero);
        }
    }

    /// <summary>Escala los bloqueos sostenidos y los reinicia tras un acceso correcto.</summary>
    [Test]
    public async Task Bloqueos_repetidos_escalan_hasta_un_dia_y_un_acceso_correcto_los_reinicia()
    {
        await RegistrarAsync();
        var mala = new SolicitudInicioSesion("wilmer@ejemplo.pe", "Otra2027");

        var primerBloqueo = await FallarHastaBloquearAsync(mala);
        _reloj.Ahora = primerBloqueo.LockedUntil.Value.AddSeconds(1);
        var segundoBloqueo = await FallarHastaBloquearAsync(mala);
        _reloj.Ahora = segundoBloqueo.LockedUntil.Value.AddSeconds(1);
        var tercerBloqueo = await FallarHastaBloquearAsync(mala);
        _reloj.Ahora = tercerBloqueo.LockedUntil.Value.AddSeconds(1);
        var acceso = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primerBloqueo.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 15, 14, 15, 0, DateTimeKind.Utc)));
            Assert.That(segundoBloqueo.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 15, 15, 15, 1, DateTimeKind.Utc)));
            Assert.That(tercerBloqueo.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 16, 15, 15, 2, DateTimeKind.Utc)));
            Assert.That(acceso.Status, Is.True);
            Assert.That(_repo.Usuarios[0].BloqueosConsecutivos, Is.Zero);
            Assert.That(_repo.Usuarios[0].UltimoIntentoFallido, Is.Null);
        }
    }

    /// <summary>Acumula el número configurado de errores y devuelve el bloqueo que se produzca.</summary>
    private async Task<ApiResponse<Sesion>> FallarHastaBloquearAsync(SolicitudInicioSesion solicitud)
    {
        ApiResponse<Sesion> resultado = null;
        for (var i = 0; i < 5; i++)
        {
            resultado = await _servicio.IniciarSesionAsync(solicitud, Navegador);
        }

        Assert.That(resultado.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));

        return resultado;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Renovar_cambia_el_token_y_revoca_el_anterior()
    {
        var sesion = (await RegistrarAsync()).Value;

        var renovada = await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(renovada.Status, Is.True);
            Assert.That(renovada.Value.TokenRefresco, Is.Not.EqualTo(sesion.TokenRefresco));
            Assert.That(_repo.Tokens.Count(t => t.RevocadoEl is null), Is.EqualTo(1));
            // Cambia el token, no la sesión: el token de acceso sigue siendo de la misma sesión.
            Assert.That(_repo.Tokens.Select(t => t.Sesion).Distinct().Count(), Is.EqualTo(1));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Reusar_un_token_ya_renovado_cierra_todas_las_sesiones()
    {
        var sesion = (await RegistrarAsync()).Value;
        var renovada = (await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Value;

        var reuso = await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador);
        var conElNuevo = await _servicio.RenovarAsync(renovada.TokenRefresco, Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reuso.AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
            Assert.That(conElNuevo.AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
            Assert.That(_repo.Tokens.All(t => t.RevocadoEl is not null), Is.True);
        }
    }

    /// <summary>Cerrar con una cookie recién rotada también cierra el token nuevo de esa sesión.</summary>
    [Test]
    public async Task Cierre_con_token_rotado_revoca_la_sesion_actual()
    {
        var sesion = (await RegistrarAsync()).Value;
        var renovada = (await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Value;
        await _servicio.CerrarSesionAsync(sesion.TokenRefresco);

        Assert.That((await _servicio.RenovarAsync(renovada.TokenRefresco, Navegador)).Status, Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Renovar_falla_si_el_token_vencio_o_no_existe()
    {
        var sesion = (await RegistrarAsync()).Value;
        _reloj.Ahora = _reloj.Ahora.AddDays(8);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
            Assert.That((await _servicio.RenovarAsync("inventado", Navegador)).AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
            Assert.That((await _servicio.RenovarAsync(null, Navegador)).AuthenticationError, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Cerrar_sesion_revoca_el_token()
    {
        var sesion = (await RegistrarAsync()).Value;

        await _servicio.CerrarSesionAsync(sesion.TokenRefresco);

        Assert.That((await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Status, Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Cambiar_empresa_solo_a_una_del_usuario_y_la_marca_como_reciente()
    {
        var sesion = (await RegistrarAsync()).Value;
        var usuarioId = _repo.Usuarios[0].Id;
        var propia = new AccesoEmpresa(5, Guid.NewGuid(), "20601234565", "Propia S.A.C.", "Administrador", ["seguridad.administrar"]);
        _repo.Accesos.Add((usuarioId, propia, null));

        var ajena = await _servicio.CambiarEmpresaAsync(sesion.TokenRefresco, Guid.NewGuid(), Navegador);
        var cambio = await _servicio.CambiarEmpresaAsync(sesion.TokenRefresco, propia.IdPublico, Navegador);
        var renovada = await _servicio.RenovarAsync(cambio.Value.TokenRefresco, Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ajena.AuthenticationError, Is.EqualTo(ErrorAutenticacion.EmpresaNoPermitida));
            Assert.That(cambio.Value.Empresa.IdPublico, Is.EqualTo(propia.IdPublico));
            Assert.That(_repo.Accesos.Single().UltimoUso, Is.EqualTo(_reloj.Ahora));
            // La renovación conserva la empresa de la sesión.
            Assert.That(renovada.Value.Empresa.IdPublico, Is.EqualTo(propia.IdPublico));
        }
    }

    /// <summary>
    /// El enlace de confirmación se guarda solo como hash, se consume una vez y habilita el inicio de sesión cuando
    /// la política lo exige.
    /// </summary>
    [Test]
    public async Task Confirmar_correo_consumo_unico_habilita_el_inicio_de_sesion()
    {
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo { RequiereConfirmacion = true, MinutosVigenciaToken = 60 }, Mfa(), SeguridadCuenta(), new OpcionesSesion(), _reloj);
        await servicio.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gómez", "Prado", "confirmar@ejemplo.pe", Clave));
        var usuario = _repo.Usuarios.Single();
        await servicio.SolicitarConfirmacionCorreoAsync(usuario.Correo);

        var antes = await servicio.IniciarSesionAsync(new SolicitudInicioSesion(usuario.Correo, Clave), Navegador);
        var confirmado = await servicio.ConfirmarCorreoAsync(_correo.TokenConfirmacion);
        var repetido = await servicio.ConfirmarCorreoAsync(_correo.TokenConfirmacion);
        var despues = await servicio.IniciarSesionAsync(new SolicitudInicioSesion(usuario.Correo, Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_correo.TokenConfirmacion, Is.Not.Empty);
            Assert.That(usuario.HashTokenConfirmacionCorreo, Is.Null);
            Assert.That(antes.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CorreoSinConfirmar));
            Assert.That(confirmado.Status, Is.True);
            Assert.That(repetido.Status, Is.False);
            Assert.That(despues.Status, Is.True);
        }
    }

    /// <summary>
    /// Al registrarse llega un código de 6 dígitos (no un enlace) y con él se confirma el correo y se puede entrar.
    /// </summary>
    [Test]
    public async Task Registro_envia_codigo_que_confirma_el_correo()
    {
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo { RequiereConfirmacion = true }, Mfa(), SeguridadCuenta(), new OpcionesSesion(), _reloj);
        await servicio.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gómez", "Prado", "codigo@ejemplo.pe", Clave));
        var codigo = _correo.CodigoConfirmacion;

        var antes = await servicio.IniciarSesionAsync(new SolicitudInicioSesion("codigo@ejemplo.pe", Clave), Navegador);
        var confirmado = await servicio.ConfirmarCorreoConCodigoAsync("codigo@ejemplo.pe", codigo);
        var despues = await servicio.IniciarSesionAsync(new SolicitudInicioSesion("codigo@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codigo, Does.Match("^[0-9]{6}$"));
            Assert.That(_correo.TokenConfirmacion, Is.Null, "El registro no envía el enlace.");
            Assert.That(antes.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CorreoSinConfirmar));
            Assert.That(confirmado.Status, Is.True);
            Assert.That(despues.Status, Is.True);
        }
    }

    /// <summary>Un reenvío reemplaza el enlace anterior y este deja de ser válido.</summary>
    [Test]
    public async Task Reenviar_confirmacion_reemplaza_el_enlace_anterior()
    {
        var servicio = Fabrica.Autenticacion(_repo, _emisor, _correo, _seguridad, new OpcionesCorreo { RequiereConfirmacion = true }, Mfa(), SeguridadCuenta(), new OpcionesSesion(), _reloj);
        await servicio.RegistrarAsync(new SolicitudRegistro("Wilmer", "Gómez", "Prado", "reenviar@ejemplo.pe", Clave));
        await servicio.SolicitarConfirmacionCorreoAsync("reenviar@ejemplo.pe");
        var primerToken = _correo.TokenConfirmacion;

        await servicio.SolicitarConfirmacionCorreoAsync("reenviar@ejemplo.pe");
        var segundoToken = _correo.TokenConfirmacion;
        var anterior = await servicio.ConfirmarCorreoAsync(primerToken);
        var actual = await servicio.ConfirmarCorreoAsync(segundoToken);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(segundoToken, Is.Not.EqualTo(primerToken));
            Assert.That(anterior.Status, Is.False);
            Assert.That(actual.Status, Is.True);
        }
    }

    /// <summary>
    /// Restablecer una clave exige un enlace vigente, no conserva el token y revoca las sesiones existentes.
    /// </summary>
    [Test]
    public async Task Restablecer_clave_consumo_unico_revoca_las_sesiones()
    {
        var sesion = (await RegistrarAsync("recuperar@ejemplo.pe")).Value;
        await _servicio.SolicitarRecuperacionAsync("recuperar@ejemplo.pe");
        var usuario = _repo.Usuarios.Single();

        var restablecida = await _servicio.RestablecerClaveAsync(_correo.TokenRecuperacion, "NuevaClave2027");
        var repetida = await _servicio.RestablecerClaveAsync(_correo.TokenRecuperacion, "OtraClave2027");
        var anterior = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion(usuario.Correo, Clave), Navegador);
        var nueva = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion(usuario.Correo, "NuevaClave2027"), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_correo.TokenRecuperacion, Is.Not.Empty);
            Assert.That(usuario.HashTokenRecuperacionClave, Is.Null);
            Assert.That(restablecida.Status, Is.True);
            Assert.That(repetida.Status, Is.False);
            Assert.That(_repo.Tokens.Single(t => t.Id == 1).RevocadoEl, Is.Not.Null);
            Assert.That(sesion.TokenRefresco, Is.Not.Empty);
            Assert.That(anterior.AuthenticationError, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
            Assert.That(nueva.Status, Is.True);
        }
    }

    /// <summary>
    /// La contraseña nueva no puede ser la actual ni una anterior; el rechazo no gasta el enlace, que sirve para elegir
    /// otra.
    /// </summary>
    [Test]
    public async Task Restablecer_clave_no_permite_repetir_una_contrasena_usada()
    {
        await RegistrarAsync("repetir@ejemplo.pe");
        await _servicio.SolicitarRecuperacionAsync("repetir@ejemplo.pe");
        var enlace = _correo.TokenRecuperacion;

        var igualALaActual = await _servicio.RestablecerClaveAsync(enlace, Clave);
        var nueva = await _servicio.RestablecerClaveAsync(enlace, "NuevaClave2027");
        await _servicio.SolicitarRecuperacionAsync("repetir@ejemplo.pe");
        var igualALaAnterior = await _servicio.RestablecerClaveAsync(_correo.TokenRecuperacion, Clave);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(igualALaActual.MessageCodes["claveNueva"], Is.EqualTo([AppResponseCodes.Messages.BusinessErrors.Validation141]));
            Assert.That(nueva.Status, Is.True, "El mismo enlace sirve después del rechazo.");
            Assert.That(igualALaAnterior.MessageCodes["claveNueva"], Is.EqualTo([AppResponseCodes.Messages.BusinessErrors.Validation141]));
            Assert.That(_repo.ClavesAnteriores, Has.Count.EqualTo(1), "Se guarda solo el hash de la contraseña reemplazada.");
        }
    }

    /// <summary>Pasado el plazo se recomienda cambiar la contraseña, sin obligar; con una contraseña reciente, no.</summary>
    [Test]
    public async Task Recomienda_cambiar_la_contrasena_pasado_el_plazo()
    {
        await RegistrarAsync("plazo@ejemplo.pe");
        var usuario = _repo.Usuarios.Single();
        var ahora = _reloj.GetUtcNow().UtcDateTime;

        usuario.ClaveCambiadaEl = ahora.AddDays(-181);
        var antigua = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("plazo@ejemplo.pe", Clave), Navegador);
        usuario.ClaveCambiadaEl = ahora.AddDays(-10);
        var reciente = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("plazo@ejemplo.pe", Clave), Navegador);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(antigua.Value.Usuario.RecomendarCambioClave, Is.True);
            Assert.That(antigua.Value.Usuario.DebeCambiarClave, Is.False, "Solo se recomienda; no se obliga.");
            Assert.That(reciente.Value.Usuario.RecomendarCambioClave, Is.False);
        }
    }

    /// <summary>
    /// Abrir el enlace lo gasta: se entrega un token para el formulario, el enlace ya no se puede volver a abrir ni usar,
    /// y la contraseña se cambia con el token del formulario.
    /// </summary>
    [Test]
    public async Task El_enlace_de_recuperacion_se_abre_una_sola_vez()
    {
        await RegistrarAsync("abrir@ejemplo.pe");
        await _servicio.SolicitarRecuperacionAsync("abrir@ejemplo.pe");
        var enlace = _correo.TokenRecuperacion;

        var abierto = await _servicio.AbrirEnlaceRecuperacionAsync(enlace);
        var otraVez = await _servicio.AbrirEnlaceRecuperacionAsync(enlace);
        var conElEnlace = await _servicio.RestablecerClaveAsync(enlace, "NuevaClave2027");
        var conElFormulario = await _servicio.RestablecerClaveAsync(abierto.Value.Token, "NuevaClave2027");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(abierto.Status, Is.True);
            Assert.That(abierto.Value.Token, Is.Not.EqualTo(enlace));
            Assert.That(abierto.Value.Expira, Is.EqualTo(_reloj.GetUtcNow().UtcDateTime.AddMinutes(15)));
            Assert.That(otraVez.Status, Is.False, "El mismo enlace no se abre dos veces.");
            Assert.That(conElEnlace.Status, Is.False, "Abierto el enlace, su token ya no sirve.");
            Assert.That(conElFormulario.Status, Is.True);
        }
    }

    /// <summary>Un enlace vencido no confirma ni permite cambiar la contraseña.</summary>
    [Test]
    public async Task Los_enlaces_vencen_en_el_tiempo_configurado()
    {
        await RegistrarAsync("vence@ejemplo.pe");
        await _servicio.SolicitarRecuperacionAsync("vence@ejemplo.pe");
        _reloj.Ahora = _reloj.Ahora.AddMinutes(61);

        var resultado = await _servicio.RestablecerClaveAsync(_correo.TokenRecuperacion, "NuevaClave2027");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(_repo.Usuarios.Single().PasswordHash, Is.EqualTo("hash:" + Clave));
        }
    }
}