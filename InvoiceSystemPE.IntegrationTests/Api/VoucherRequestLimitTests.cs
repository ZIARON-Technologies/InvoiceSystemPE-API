using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Security;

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
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Comprueba que el límite del voucher se aplique antes de leer el formulario.</summary>
[TestFixture]
public sealed class VoucherRequestLimitTests
{
    /// <summary>Rechaza solicitudes excesivas y configuración inválida sin ejecutar la acción.</summary>
    [TestCase(2049, true, 1024, 2048, 413)]
    [TestCase(100, false, 1024, 2048, 409)]
    [TestCase(100, true, 2048, 2048, 409)]
    public async Task Rejects_before_of_processing(long length, bool enabled, int file, int request, int expected)
    {
        var (context, _) = CreateContext(new TransferOptions { Enabled = enabled, MaxBytesVoucher = file, MaxVoucherRequestBytes = request }, length);
        var executed = false;
        await new VoucherRequestLimitAttribute().OnResourceExecutionAsync(context, () => { executed = true; return Task.FromResult(new ResourceExecutedContext(context, [])); });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(executed, Is.False);
            Assert.That(((IStatusCodeActionResult)context.Result).StatusCode, Is.EqualTo(expected));
            Assert.That(((ApiResponse<object>)((ObjectResult)context.Result).Value).Status, Is.False);
            Assert.That(((ApiResponse<object>)((ObjectResult)context.Result).Value).ErrorCode, Is.EqualTo(expected.ToString()));
        }
    }

    /// <summary>Configura el límite del servidor aun con transferencia sin Content-Length.</summary>
    [Test]
    public async Task Configures_limit_before_of_read_the_body()
    {
        var (context, feature) = CreateContext(new TransferOptions { Enabled = true, MaxBytesVoucher = 1024, MaxVoucherRequestBytes = 2048 }, null);
        var executed = false;
        await new VoucherRequestLimitAttribute().OnResourceExecutionAsync(context, () => { executed = true; return Task.FromResult(new ResourceExecutedContext(context, [])); });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(executed, Is.True);
            Assert.That(feature.MaxRequestBodySize, Is.EqualTo(2048));
        }
    }

    /// <summary>No procesa el formulario si el servidor no permite comprobar el límite.</summary>
    [Test]
    public async Task Rejects_if_the_limit_of_server_not_is_verifiable()
    {
        var (context, feature) = CreateContext(new TransferOptions { Enabled = true, MaxBytesVoucher = 1024, MaxVoucherRequestBytes = 2048 }, null);
        feature.ReadOnly = true;
        feature.MaxRequestBodySize = null;
        await new VoucherRequestLimitAttribute().OnResourceExecutionAsync(context, () => throw new AssertionException("No debe procesar el formulario."));

        Assert.That(((IStatusCodeActionResult)context.Result).StatusCode, Is.EqualTo(503));
    }

    /// <summary>Un rechazo del servidor por tamaño conserva el código 413 y el formato de la API.</summary>
    [Test]
    public async Task Request_excessive_of_server_not_converts_in_error_internal()
    {
        var http = new DefaultHttpContext();
        await using var output = new MemoryStream();
        http.Response.Body = output;
        var middleware = new ExceptionMiddleware(_ => throw new BadHttpRequestException("Cuerpo demasiado grande", 413), NullLogger<ExceptionMiddleware>.Instance, new FakeEvents());

        await middleware.Invoke(http);
        output.Position = 0;
        using var json = await JsonDocument.ParseAsync(output);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(http.Response.StatusCode, Is.EqualTo(413));
            Assert.That(json.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("413"));
        }
    }

    /// <summary>Una solicitud cancelada por el cliente no se registra como error interno.</summary>
    [Test]
    public async Task Cancellation_of_customer_not_treats_as_error_internal()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var http = new DefaultHttpContext { RequestAborted = cancellation.Token };
        await using var output = new MemoryStream();
        http.Response.Body = output;
        var record = new FakeAuditLog();
        var middleware = new ExceptionMiddleware(_ => throw new OperationCanceledException(), record, new FakeEvents());

        await middleware.Invoke(http);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(output.Length, Is.Zero);
            Assert.That(record.Text, Is.Null);
        }
    }

    /// <summary>Un fallo imprevisto no devuelve ni registra el contenido sensible de la excepción.</summary>
    [Test]
    public async Task Error_unexpected_returns_format_uniform_without_expose_exception()
    {
        const string secret = "DATO-FICTICIO-SENSIBLE";
        var http = new DefaultHttpContext { TraceIdentifier = "test-tracking" };
        await using var output = new MemoryStream();
        http.Response.Body = output;
        var logger = new FakeAuditLog();
        var events = new FakeEvents();
        var middleware = new ExceptionMiddleware(_ => throw new InvalidOperationException(secret), logger, events);

        await middleware.Invoke(http);
        output.Position = 0;
        using var json = await JsonDocument.ParseAsync(output);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(http.Response.StatusCode, Is.EqualTo(500));
            Assert.That(json.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(json.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("500"));
            Assert.That(json.RootElement.GetProperty("metadata").GetProperty("traceId").GetString(), Is.EqualTo("test-tracking"));
            Assert.That(json.RootElement.ToString(), Does.Not.Contain(secret));
            Assert.That(logger.Text, Does.Not.Contain(secret));
            Assert.That(logger.Exception, Is.Null);
            Assert.That(events.List, Has.Count.EqualTo(1));
            Assert.That(events.List[0].Type, Is.EqualTo(TechnicalEvents.ControlledNotError));
            Assert.That(events.List[0].Correlation, Is.EqualTo("test-tracking"));
            Assert.That(events.List[0].Message, Is.EqualTo(nameof(InvalidOperationException)));
        }
    }

    private sealed class FakeEvents : ITechnicalEventLog
    {
        public List<TechnicalEvent> List { get; } = [];
        public bool Register(TechnicalEvent eventItem)
        {
            List.Add(eventItem);
            return true;
        }
    }

    private sealed class FakeAuditLog : ILogger<ExceptionMiddleware>
    {
        public string Text { get; private set; }
        public Exception Exception { get; private set; }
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
            Text = formatter(state, exception);
            Exception = exception;
        }
    }

    private static (ResourceExecutingContext Context, FakeLimit Feature) CreateContext(TransferOptions options, long? length)
    {
        var services = new ServiceCollection().AddSingleton(options).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.Request.ContentLength = length;
        var feature = new FakeLimit();
        http.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary());

        return (new ResourceExecutingContext(action, [], []), feature);
    }

    private sealed class FakeLimit : IHttpMaxRequestBodySizeFeature
    {
        public bool ReadOnly { get; set; }
        public bool IsReadOnly => ReadOnly;
        public long? MaxRequestBodySize { get; set; }
    }
}