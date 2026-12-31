using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.UnitTests.Autenticacion;

using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.UnitTests.Suscripciones;

/// <summary>Avisos de renovación del plan: solo en los días de aviso, a los propietarios y una sola vez por día.</summary>
[TestFixture]
public class AvisosRenovacionServiceTests
{
    private RelojFijo _reloj = null;
    private AvisosFalsos _avisos = null;
    private CorreoFalso _correo = null;
    private AvisosRenovacionService _servicio = null;

    /// <summary>15/01/2027, 9:00 en Perú.</summary>
    [SetUp]
    public void SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _avisos = new AvisosFalsos();
        _correo = new CorreoFalso();
        _servicio = new AvisosRenovacionService(_avisos, _correo, _reloj, NullLogger<AvisosRenovacionService>.Instance);
    }

    /// <summary>Avisa a los 7, 3 y 1 día y el mismo día; los demás días no.</summary>
    [TestCase(7, true)]
    [TestCase(3, true)]
    [TestCase(1, true)]
    [TestCase(0, true)]
    [TestCase(5, false)]
    [TestCase(2, false)]
    public async Task Avisa_solo_en_los_dias_de_aviso(int dias, bool avisa)
    {
        _avisos.Suscripciones.Add(Suscripcion(1, dias));

        var enviados = await _servicio.EnviarPendientesAsync();

        Assert.That(enviados, Is.EqualTo(avisa ? 2 : 0), "Un correo por propietario.");
    }

    /// <summary>Si el proceso corre otra vez el mismo día, no repite el aviso.</summary>
    [Test]
    public async Task No_repite_el_aviso_el_mismo_dia()
    {
        _avisos.Suscripciones.Add(Suscripcion(1, 3));

        var primera = await _servicio.EnviarPendientesAsync();
        _reloj.Ahora = _reloj.Ahora.AddHours(3);
        var segunda = await _servicio.EnviarPendientesAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera, Is.EqualTo(2));
            Assert.That(segunda, Is.Zero);
            Assert.That(_correo.Enviados.OfType<CorreoAlerta>().First().Mensaje, Does.Contain("Pyme vence en 3 días"));
            Assert.That(_correo.Enviados.OfType<CorreoAlerta>().First().Ruta, Is.EqualTo("/configuracion/plan"));
        }
    }

    /// <summary>El mismo día del vencimiento el texto lo dice.</summary>
    [Test]
    public async Task El_dia_del_vencimiento_avisa_que_vence_hoy()
    {
        _avisos.Suscripciones.Add(Suscripcion(1, 0));

        await _servicio.EnviarPendientesAsync();

        Assert.That(_correo.Enviados.OfType<CorreoAlerta>().First().Mensaje, Does.Contain("vence hoy"));
    }

    /// <summary>Sin servicio de correo no se intenta nada ni se registra el aviso.</summary>
    [Test]
    public async Task Sin_correo_no_envia()
    {
        _correo.Disponible = false;
        _avisos.Suscripciones.Add(Suscripcion(1, 3));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _servicio.EnviarPendientesAsync(), Is.Zero);
            Assert.That(_avisos.Registrados, Is.Empty);
        }
    }

    /// <summary>Suscripción de una cuenta que vence dentro de <paramref name="dias"/> días (a las 23:00 de Perú).</summary>
    private static SuscripcionPorVencer Suscripcion(int cuentaId, int dias)
    {
        var vence = new DateTime(2027, 1, 15, 23, 0, 0, DateTimeKind.Unspecified).AddDays(dias) - InvoiceSystemPE.Domain.Sunat.HoraPeru.DiferenciaUtc;
        return new SuscripcionPorVencer(cuentaId, "Pyme", DateTime.SpecifyKind(vence, DateTimeKind.Utc), [("duena@andina.pe", "Ana"), ("socio@andina.pe", "Luis")]);
    }

    /// <summary>Repositorio en memoria de suscripciones y avisos.</summary>
    private sealed class AvisosFalsos : IRepositorioAvisosRenovacion
    {
        /// <summary>Suscripciones que devuelve la consulta.</summary>
        public List<SuscripcionPorVencer> Suscripciones { get; } = [];

        /// <summary>Avisos registrados.</summary>
        public List<(int CuentaId, string Accion, DateTime Fecha)> Registrados { get; } = [];

        /// <inheritdoc />
        public Task<IReadOnlyList<SuscripcionPorVencer>> PorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SuscripcionPorVencer>>([.. Suscripciones.Where(s => s.Vence >= desde && s.Vence < hasta)]);

        /// <inheritdoc />
        public Task<bool> AvisoRegistradoAsync(int cuentaId, string accion, DateTime desde, CancellationToken cancellationToken = default) =>
            Task.FromResult(Registrados.Exists(r => r.CuentaId == cuentaId && r.Accion == accion && r.Fecha >= desde));

        /// <inheritdoc />
        public Task RegistrarAvisoAsync(int cuentaId, string accion, DateTime fechaUtc, CancellationToken cancellationToken = default)
        {
            Registrados.Add((cuentaId, accion, fechaUtc));
            return Task.CompletedTask;
        }
    }
}