using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba que el límite del voucher se aplique antes de leer el formulario.</summary>
[TestFixture]
public sealed class LimiteSolicitudVoucherTests
{
    /// <summary>Rechaza solicitudes excesivas y configuración inválida sin ejecutar la acción.</summary>
    [TestCase(2049, true, 1024, 2048, 413)]
    [TestCase(100, false, 1024, 2048, 409)]
    [TestCase(100, true, 2048, 2048, 409)]
    public async Task Rechaza_antes_del_procesamiento(long longitud, bool habilitado, int archivo, int solicitud, int esperado)
    {
        var (contexto, _) = CrearContexto(new OpcionesTransferencia { Habilitado = habilitado, MaxBytesVoucher = archivo, MaxBytesSolicitudVoucher = solicitud }, longitud);
        var ejecutado = false;
        await new LimiteSolicitudVoucherAttribute().OnResourceExecutionAsync(contexto, () => { ejecutado = true; return Task.FromResult(new ResourceExecutedContext(contexto, [])); });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ejecutado, Is.False);
            Assert.That(((IStatusCodeActionResult)contexto.Result).StatusCode, Is.EqualTo(esperado));
            Assert.That(((ApiResponse<object>)((ObjectResult)contexto.Result).Value).Status, Is.False);
            Assert.That(((ApiResponse<object>)((ObjectResult)contexto.Result).Value).ErrorCode, Is.EqualTo(esperado.ToString()));
        }
    }

    /// <summary>Configura el límite del servidor aun con transferencia sin Content-Length.</summary>
    [Test]
    public async Task Configura_limite_antes_de_leer_el_cuerpo()
    {
        var (contexto, feature) = CrearContexto(new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024, MaxBytesSolicitudVoucher = 2048 }, null);
        var ejecutado = false;
        await new LimiteSolicitudVoucherAttribute().OnResourceExecutionAsync(contexto, () => { ejecutado = true; return Task.FromResult(new ResourceExecutedContext(contexto, [])); });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ejecutado, Is.True);
            Assert.That(feature.MaxRequestBodySize, Is.EqualTo(2048));
        }
    }

    /// <summary>No procesa el formulario si el servidor no permite comprobar el límite.</summary>
    [Test]
    public async Task Rechaza_si_el_limite_del_servidor_no_es_verificable()
    {
        var (contexto, feature) = CrearContexto(new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 1024, MaxBytesSolicitudVoucher = 2048 }, null);
        feature.SoloLectura = true;
        feature.MaxRequestBodySize = null;
        await new LimiteSolicitudVoucherAttribute().OnResourceExecutionAsync(contexto, () => throw new AssertionException("No debe procesar el formulario."));

        Assert.That(((IStatusCodeActionResult)contexto.Result).StatusCode, Is.EqualTo(503));
    }

    /// <summary>Un rechazo del servidor por tamaño conserva el código 413 y el formato de la API.</summary>
    [Test]
    public async Task Solicitud_excesiva_del_servidor_no_se_convierte_en_error_interno()
    {
        var http = new DefaultHttpContext();
        await using var salida = new MemoryStream();
        http.Response.Body = salida;
        var middleware = new ExceptionMiddleware(_ => throw new BadHttpRequestException("Cuerpo demasiado grande", 413), NullLogger<ExceptionMiddleware>.Instance, new EventosFalsos());

        await middleware.Invoke(http);
        salida.Position = 0;
        using var json = await JsonDocument.ParseAsync(salida);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(http.Response.StatusCode, Is.EqualTo(413));
            Assert.That(json.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("413"));
        }
    }

    /// <summary>Una solicitud cancelada por el cliente no se registra como error interno.</summary>
    [Test]
    public async Task Cancelacion_del_cliente_no_se_trata_como_error_interno()
    {
        using var cancelacion = new CancellationTokenSource();
        await cancelacion.CancelAsync();
        var http = new DefaultHttpContext { RequestAborted = cancelacion.Token };
        await using var salida = new MemoryStream();
        http.Response.Body = salida;
        var registro = new RegistroFalso();
        var middleware = new ExceptionMiddleware(_ => throw new OperationCanceledException(), registro, new EventosFalsos());

        await middleware.Invoke(http);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(salida.Length, Is.Zero);
            Assert.That(registro.Texto, Is.Null);
        }
    }

    /// <summary>Un fallo imprevisto no devuelve ni registra el contenido sensible de la excepción.</summary>
    [Test]
    public async Task Error_inesperado_devuelve_formato_uniforme_sin_exponer_excepcion()
    {
        const string secreto = "DATO-FICTICIO-SENSIBLE";
        var http = new DefaultHttpContext { TraceIdentifier = "seguimiento-prueba" };
        await using var salida = new MemoryStream();
        http.Response.Body = salida;
        var logger = new RegistroFalso();
        var eventos = new EventosFalsos();
        var middleware = new ExceptionMiddleware(_ => throw new InvalidOperationException(secreto), logger, eventos);

        await middleware.Invoke(http);
        salida.Position = 0;
        using var json = await JsonDocument.ParseAsync(salida);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(http.Response.StatusCode, Is.EqualTo(500));
            Assert.That(json.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(json.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("500"));
            Assert.That(json.RootElement.GetProperty("metadata").GetProperty("traceId").GetString(), Is.EqualTo("seguimiento-prueba"));
            Assert.That(json.RootElement.ToString(), Does.Not.Contain(secreto));
            Assert.That(logger.Texto, Does.Not.Contain(secreto));
            Assert.That(logger.Excepcion, Is.Null);
            Assert.That(eventos.Lista, Has.Count.EqualTo(1));
            Assert.That(eventos.Lista[0].Tipo, Is.EqualTo(EventosTecnicos.ErrorNoControlado));
            Assert.That(eventos.Lista[0].Correlacion, Is.EqualTo("seguimiento-prueba"));
            Assert.That(eventos.Lista[0].Mensaje, Is.EqualTo(nameof(InvalidOperationException)));
        }
    }

    private sealed class EventosFalsos : IRegistroEventosTecnicos
    {
        public List<EventoTecnico> Lista { get; } = [];
        public bool Registrar(EventoTecnico evento)
        {
            Lista.Add(evento);
            return true;
        }
    }

    private sealed class RegistroFalso : ILogger<ExceptionMiddleware>
    {
        public string Texto { get; private set; }
        public Exception Excepcion { get; private set; }
        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            Texto = formatter(state, exception);
            Excepcion = exception;
        }
    }

    private static (ResourceExecutingContext Contexto, LimiteFalso Feature) CrearContexto(OpcionesTransferencia opciones, long? longitud)
    {
        var servicios = new ServiceCollection().AddSingleton(opciones).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = servicios };
        http.Request.ContentLength = longitud;
        var feature = new LimiteFalso();
        http.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
        var accion = new ActionContext(http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary());

        return (new ResourceExecutingContext(accion, [], []), feature);
    }

    private sealed class LimiteFalso : IHttpMaxRequestBodySizeFeature
    {
        public bool SoloLectura { get; set; }
        public bool IsReadOnly => SoloLectura;
        public long? MaxRequestBodySize { get; set; }
    }
}