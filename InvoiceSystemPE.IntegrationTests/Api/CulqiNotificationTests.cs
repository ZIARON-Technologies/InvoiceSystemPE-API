using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Infrastructure.Payments;
using InvoiceSystemPE.WebAPI.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica autenticación y límites del receptor de eventos de prueba.</summary>
[TestFixture]
public sealed class CulqiNotificationTests
{
    private sealed class FakeProcessor : IPaymentEventProcessor
    {
        public string EventId { get; private set; }

        public Task<ApiResponse<bool>> ProcessAsync(string eventId, CancellationToken cancellationToken = default)
        {
            EventId = eventId;
            return Task.FromResult(ApiResponse<bool>.Ok(true));
        }
    }

    /// <summary>Un aviso sin credenciales no debe alcanzar al procesador.</summary>
    [Test]
    public async Task Rejects_notification_without_authentication()
    {
        var processor = new FakeProcessor();
        var controller = CreateController(processor, false);

        var response = await controller.Receive(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response, Is.TypeOf<UnauthorizedResult>());
            Assert.That(processor.EventId, Is.Null);
        }
    }

    /// <summary>Una notificación autenticada entrega solo el identificador al procesador.</summary>
    [Test]
    public async Task Delivery_only_identifier_of_event_authenticated()
    {
        var processor = new FakeProcessor();
        var controller = CreateController(processor, true);

        var response = await controller.Receive(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response, Is.TypeOf<OkResult>());
            Assert.That(processor.EventId, Is.EqualTo("evt_test_123"));
        }
    }

    private static CulqiNotificationController CreateController(FakeProcessor processor, bool authorize)
    {
        const string user = "test-user";
        const string password = "clave-ficticia-de-prueba-con-32-caracteres";
        var config = Options.Create(new CulqiOptions { Enabled = true, Notifications = new CulqiNotificationOptions { Enabled = true, User = user, Password = password, MaxBytes = 1024 } });
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"id\":\"evt_test_123\",\"type\":\"dato-no-confiable\"}"));
        if (authorize)
        {
            context.Request.Headers.Authorization = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"));
        }

        return new CulqiNotificationController(config, processor) { ControllerContext = new ControllerContext { HttpContext = context } };
    }
}