using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Infrastructure.Pagos;
using InvoiceSystemPE.WebAPI.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica autenticación y límites del receptor de eventos de prueba.</summary>
[TestFixture]
public sealed class NotificacionesCulqiTests
{
    private sealed class ProcesadorFalso : IProcesadorEventosPago
    {
        public string EventoId { get; private set; }

        public Task<ApiResponse<bool>> ProcesarAsync(string eventoId, CancellationToken cancellationToken = default)
        {
            EventoId = eventoId;
            return Task.FromResult(ApiResponse<bool>.Ok(true));
        }
    }

    /// <summary>Un aviso sin credenciales no debe alcanzar al procesador.</summary>
    [Test]
    public async Task Rechaza_notificacion_sin_autenticacion()
    {
        var procesador = new ProcesadorFalso();
        var controlador = CrearControlador(procesador, false);

        var respuesta = await controlador.Recibir(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta, Is.TypeOf<UnauthorizedResult>());
            Assert.That(procesador.EventoId, Is.Null);
        }
    }

    /// <summary>Una notificación autenticada entrega solo el identificador al procesador.</summary>
    [Test]
    public async Task Entrega_solo_identificador_del_evento_autenticado()
    {
        var procesador = new ProcesadorFalso();
        var controlador = CrearControlador(procesador, true);

        var respuesta = await controlador.Recibir(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta, Is.TypeOf<OkResult>());
            Assert.That(procesador.EventoId, Is.EqualTo("evt_test_123"));
        }
    }

    private static NotificacionesCulqiController CrearControlador(ProcesadorFalso procesador, bool autorizar)
    {
        const string usuario = "usuario-prueba";
        const string clave = "clave-ficticia-de-prueba-con-32-caracteres";
        var config = Options.Create(new OpcionesCulqi { Habilitado = true, Notificaciones = new OpcionesNotificacionesCulqi { Habilitado = true, Usuario = usuario, Clave = clave, MaxBytes = 1024 } });
        var contexto = new DefaultHttpContext();
        contexto.Request.Scheme = "https";
        contexto.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"id\":\"evt_test_123\",\"type\":\"dato-no-confiable\"}"));
        if (autorizar)
        {
            contexto.Request.Headers.Authorization = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{usuario}:{clave}"));
        }

        return new NotificacionesCulqiController(config, procesador) { ControllerContext = new ControllerContext { HttpContext = contexto } };
    }
}