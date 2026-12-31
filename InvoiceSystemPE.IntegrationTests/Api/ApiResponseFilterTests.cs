using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.WebAPI.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using System.Reflection;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica que el envoltorio conserve descargas y metadatos de autorización.</summary>
[TestFixture]
public sealed class ApiResponseFilterTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>Los modelos de catálogo conservan los nombres JSON anteriores.</summary>
    [Test]
    public void Models_of_catalog_keep_its_form_json()
    {
        var option = new InvoiceSystemPE.Application.Shared.CatalogOption("01", "Factura");
        var destination = new InvoiceSystemPE.Application.Shared.ResponseDestination("cliente@ejemplo.pe");
        var product = new InvoiceSystemPE.Application.Catalogs.CatalogProduct("123", "Producto");
        var validation = new InvoiceSystemPE.Application.Catalogs.ProductValidation("123", true, "Producto");
        var ubigeo = new InvoiceSystemPE.Application.Catalogs.UbigeoCatalogEntry("150101", "Lima", "Lima", "Lima");
        var catalog = new InvoiceSystemPE.Application.Catalogs.CatalogDetail("01", "Tipos", [new("01", "Factura", null, null)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(JsonSerializer.Serialize(option, JsonOptions), Is.EqualTo("{\"code\":\"01\",\"name\":\"Factura\"}"));
            Assert.That(JsonSerializer.Serialize(destination, JsonOptions), Is.EqualTo("{\"destination\":\"cliente@ejemplo.pe\"}"));
            Assert.That(JsonSerializer.Serialize(product, JsonOptions), Is.EqualTo("{\"code\":\"123\",\"description\":\"Producto\"}"));
            Assert.That(JsonSerializer.Serialize(validation, JsonOptions), Is.EqualTo("{\"code\":\"123\",\"isValid\":true,\"description\":\"Producto\"}"));
            Assert.That(JsonSerializer.Serialize(ubigeo, JsonOptions), Is.EqualTo("{\"code\":\"150101\",\"department\":\"Lima\",\"province\":\"Lima\",\"district\":\"Lima\"}"));
            Assert.That(JsonSerializer.Serialize(catalog, JsonOptions), Is.EqualTo("{\"number\":\"01\",\"name\":\"Tipos\",\"items\":[{\"code\":\"01\",\"description\":\"Factura\",\"validFrom\":null,\"validUntil\":null}]}"));
        }
    }
    /// <summary>La reautenticación sin sesión devuelve un mensaje y código reconocibles.</summary>
    [Test]
    public async Task Reauthentication_without_session_includes_message_and_code()
    {
        var controller = new InvoiceSystemPE.WebAPI.Controllers.AccountSecurityController(null, null)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await controller.Reauthenticate(null, CancellationToken.None);
        var context = Context(result);
        new ApiResponseFilter().OnResultExecuting(context);
        var response = (ApiResponse<InvoiceSystemPE.Application.Authentication.ReauthenticatedToken>)((ObjectResult)context.Result).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((ObjectResult)context.Result).StatusCode, Is.EqualTo(StatusCodes.Status401Unauthorized));
            Assert.That(response.Message, Is.EqualTo(AppResponseMessages.Authentication.SessionExpired));
            Assert.That(response.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SessionExpired));
        }
    }
    /// <summary>Las descargas y las respuestas sin contenido no se envuelven.</summary>
    [Test]
    public void Download_and_response_without_content_remain_intact()
    {
        IActionResult[] results = [new FileContentResult([1, 2, 3], "application/pdf"), new NoContentResult(), new StatusCodeResult(StatusCodes.Status205ResetContent)];
        foreach (var result in results)
        {
            var context = Context(result);
            new ApiResponseFilter().OnResultExecuting(context);
            Assert.That(context.Result, Is.SameAs(result));
        }
    }

    /// <summary>Una respuesta creada sin cuerpo recibe el mensaje de la operación sin cambiar el estado.</summary>
    [Test]
    public void Success_without_body_includes_message_and_keeps_status()
    {
        var context = Context(new StatusCodeResult(StatusCodes.Status201Created));

        new ApiResponseFilter().OnResultExecuting(context);
        var result = (ObjectResult)context.Result;
        var response = (ApiResponse<object>)result.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.StatusCode, Is.EqualTo(StatusCodes.Status201Created));
            Assert.That(response.Message, Is.EqualTo(AppResponseMessages.Success.Operation));
            Assert.That(response.Value, Is.Null);
        }
    }

    /// <summary>Un desafío MFA mantiene el mensaje preparado por Application.</summary>
    [Test]
    public void Start_with_challenge_uses_message_of_verification()
    {
        var response = ApiResponse<object>.Ok(new { challenge = true }, AppResponseMessages.Authentication.SecondFactorRequired, AppResponseCodes.Messages.Authentication.SecondFactorRequired);
        var result = new ObjectResult(response) { StatusCode = StatusCodes.Status202Accepted };
        var context = Context(result);

        new ApiResponseFilter().OnResultExecuting(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.SameAs(result));
            Assert.That(response.Message, Is.EqualTo(AppResponseMessages.Authentication.SecondFactorRequired));
            Assert.That(response.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SecondFactorRequired));
        }
    }

    /// <summary>Una respuesta ya envuelta no se vuelve a envolver si el valor tiene otro tipo.</summary>
    [Test]
    public void Response_typed_not_wraps_again()
    {
        var response = new ApiResponse<string>(true, "datum", AppResponseMessages.Success.Query);
        var result = new OkObjectResult(response);
        var context = Context(result);

        new ApiResponseFilter().OnResultExecuting(context);

        Assert.That(context.Result, Is.SameAs(result));
    }

    /// <summary>El indicador de MFA sobrevive al envolver el rechazo de autorización.</summary>
    [Test]
    public void Error_of_reauthentication_keeps_the_indicator_mfa()
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Confirma tu identidad." };
        problem.Extensions["code"] = "reauthentication-required";
        problem.Extensions["requiresCode"] = true;
        var context = Context(new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden });
        new ApiResponseFilter().OnResultExecuting(context);
        var response = (ApiResponse<object>)((ObjectResult)context.Result).Value;
        var metadata = (Dictionary<string, object>)response.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Status, Is.False);
            Assert.That(response.ErrorCode, Is.EqualTo("reauthentication-required"));
            Assert.That(metadata["requiresCode"], Is.True);
        }
    }

    /// <summary>El código trazable complementa al código de error sin modificarlo.</summary>
    [Test]
    public void Response_with_message_cataloged_keeps_code_of_error_and_adds_code_of_message()
    {
        var response = new ApiResponse<object>(false, null, AppResponseMessages.Authentication.InvalidCredentials, "401");
        var json = JsonSerializer.SerializeToElement(response, JsonOptions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(json.GetProperty("message").GetString(), Is.EqualTo(AppResponseMessages.Authentication.InvalidCredentials));
            Assert.That(json.GetProperty("messageCode").GetString(), Is.EqualTo("Authentication.InvalidCredentials"));
        }
    }

    /// <summary>Las pasarelas conservan su respuesta vacía y omiten las páginas de estado.</summary>
    [Test]
    public void Notifications_of_gateway_keep_its_response()
    {
        var result = new OkResult();
        var context = Context(result);
        context.ActionDescriptor.EndpointMetadata = [new SkipStatusCodePagesAttribute()];

        new ApiResponseFilter().OnResultExecuting(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.SameAs(result));
            Assert.That(typeof(WebAPI.Controllers.CulqiNotificationController).GetCustomAttribute<SkipStatusCodePagesAttribute>(), Is.Not.Null);
            Assert.That(typeof(WebAPI.Controllers.IzipayNotificationController).GetCustomAttribute<SkipStatusCodePagesAttribute>(), Is.Not.Null);
        }
    }

    /// <summary>Un texto externo desconocido no recibe un código inventado.</summary>
    [Test]
    public void Response_with_message_external_not_invents_code_of_message()
    {
        var response = new ApiResponse<object>(false, null, "Mensaje externo no catalogado.", "502");
        var json = JsonSerializer.SerializeToElement(response, JsonOptions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("502"));
            Assert.That(json.TryGetProperty("messageCode", out _), Is.False);
        }
    }
    /// <summary>El filtro conserva el mensaje y código preparados por Application.</summary>
    [Test]
    public void Response_correct_keeps_message_of_application()
    {
        var response = ApiResponse<string>.Ok("uno", AppResponseMessages.Operations.ProductsListed, AppResponseCodes.Messages.Operations.ProductsListed);
        var result = new OkObjectResult(response);
        var context = Context(result);

        new ApiResponseFilter().OnResultExecuting(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.SameAs(result));
            Assert.That(response.Message, Is.EqualTo(AppResponseMessages.Operations.ProductsListed));
            Assert.That(response.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Operations.ProductsListed));
            Assert.That(response.ErrorCode, Is.Null);
        }
    }
    /// <summary>Los controladores no vuelven a definir mensajes que pertenecen a Application.</summary>
    [Test]
    public void Controllers_not_declare_messages_of_operation()
    {
        var actions = typeof(WebAPI.Program).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type))
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes().Any(attribute => attribute.GetType().Name == "ApiResponseMessageAttribute"))
            .Select(method => $"{method.DeclaringType?.Name}.{method.Name}")
            .ToArray();

        Assert.That(actions, Is.Empty);
    }
    /// <summary>Los endpoints JSON documentan ApiResponse; las descargas y respuestas vacías tienen contratos propios.</summary>
    [Test]
    public void Endpoints_json_document_response_or_message()
    {
        var exceptions = new HashSet<string>(StringComparer.Ordinal)
        {
            "AuthController.SignOut",
            "AuthController.ChangePassword",
            "AuthController.ResetPasswordWithCode",
            "AuthController.ConfirmEmailWithCode",
            "AuthController.ConfirmEmail",
            "AuthController.ResetPassword",
            "SharedDocumentsController.DownloadPdf",
            "DocumentController.DownloadXml",
            "DocumentController.DownloadCdr",
            "DocumentController.GeneratePdf",
            "DocumentController.RevokeSharedLink",
            "DocumentController.DownloadBulk",
            "CompanyController.Exit",
            "CompanyController.Deactivate",
            "DespatchAdvicesController.DownloadXml",
            "DespatchAdvicesController.DownloadCdr",
            "DespatchAdvicesController.GeneratePdf",
            "CulqiNotificationController.Receive",
            "IzipayNotificationController.Receive",
            "PanelController.ExportSales",
            "PanelController.ExportSire",
            "PlatformVouchersController.Download",
            "WebhooksController.Delete",
            "PublicDocumentsV1Controller.DownloadXml",
            "PublicDocumentsV1Controller.DownloadCdr",
            "PublicDocumentsV1Controller.GeneratePdf",
            "PublicDespatchAdvicesV1Controller.DownloadXml",
            "PublicDespatchAdvicesV1Controller.DownloadCdr",
            "PublicDespatchAdvicesV1Controller.GeneratePdf",
        };
        var incomplete = typeof(WebAPI.Program).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type))
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any() &&
                !method.GetCustomAttributes<ProducesResponseTypeAttribute>().Any(response =>
                    response.StatusCode is 204 or 205 ||
                    response.StatusCode is >= 200 and < 300 && response.Type is { IsGenericType: true } type &&
                    type.GetGenericTypeDefinition() == typeof(ApiResponse<>)))
            .Select(method => $"{method.DeclaringType?.Name}.{method.Name}")
            .Where(name => !exceptions.Contains(name))
            .ToArray();

        Assert.That(incomplete, Is.Empty);
    }

    /// <summary>Al preparar un fallo de autenticación se conservan el estado y el código de error.</summary>
    [Test]
    public void Error_of_authentication_keeps_status_and_code()
    {
        var source = ApiResponse<InvoiceSystemPE.Application.Authentication.Session>.AuthenticationFailure(InvoiceSystemPE.Application.Authentication.AuthenticationErrorKind.ReplacedSession);
        var result = source.ConvertAuthenticationFailure<object>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.HttpStatusCode, Is.EqualTo(401));
            Assert.That(result.ErrorCode, Is.EqualTo(AppResponseCodes.SessionReplacedError));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SessionReplaced));
            Assert.That(result.AuthenticationError, Is.EqualTo(source.AuthenticationError));
        }
    }
    /// <summary>El código explícito distingue mensajes iguales usados en contextos diferentes.</summary>
    [Test]
    public void Success_with_text_ambiguous_keeps_code_explicit()
    {
        var response = ApiResponse<bool>.Ok(true, AppResponseMessages.SharedErrors.OperatorUnavailable, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        var result = new OkObjectResult(response);
        var context = Context(result);

        new ApiResponseFilter().OnResultExecuting(context);

        Assert.That(response.MessageCode, Is.EqualTo(AppResponseCodes.Messages.SharedErrors.OperatorUnavailable));
    }
    /// <summary>Los errores de campo conservan sus mensajes y exponen códigos trazables.</summary>
    [Test]
    public void Response_of_validation_keeps_details_and_adds_codes_by_field()
    {
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["code"] = [AppResponseMessages.Product.InvalidCode]
        })
        { Status = StatusCodes.Status400BadRequest, Title = AppResponseMessages.Error.InvalidData };
        var context = Context(new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest });

        new ApiResponseFilter().OnResultExecuting(context);
        var response = (ApiResponse<object>)((ObjectResult)context.Result).Value;
        var errors = (IDictionary<string, string[]>)response.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.ErrorCode, Is.EqualTo("400"));
            Assert.That(errors["code"], Does.Contain(AppResponseMessages.Product.InvalidCode));
            Assert.That(response.MessageCodes["code"], Does.Contain("Product.InvalidCode"));
        }
    }
    /// <summary>Un texto compartido entre categorías no recibe un código arbitrario.</summary>
    [Test]
    public void Message_ambiguous_only_uses_a_code_provided_expressly()
    {
        var implicitValue = new ApiResponse<object>(false, null, AppResponseMessages.SharedErrors.OperatorUnavailable, "403");
        var explicitValue = new ApiResponse<object>(false, null, AppResponseMessages.SharedErrors.OperatorUnavailable, "403", messageCode: AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(implicitValue.MessageCode, Is.Null);
            Assert.That(explicitValue.MessageCode, Is.EqualTo("SharedErrors.OperatorUnavailable"));
        }
    }
    /// <summary>Cada mensaje fijo tiene un código correspondiente en el catálogo.</summary>
    [Test]
    public void Catalog_of_codes_covers_all_the_messages_fixed()
    {
        var missing = new List<string>();
        foreach (var category in typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public))
        {
            var fields = category.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string));
            var codes = typeof(AppResponseCodes.Messages).GetNestedType(category.Name, BindingFlags.Public);
            foreach (var field in fields)
            {
                var code = codes?.GetField(field.Name, BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue();
                if (!Equals(code, $"{category.Name}.{field.Name}"))
                {
                    missing.Add($"{category.Name}.{field.Name}");
                }
            }
        }

        Assert.That(missing, Is.Empty, "Cada mensaje fijo debe tener un código estable.");
    }
    /// <summary>Los códigos explícitos de mensajes dinámicos llegan junto a los errores de campo.</summary>
    [Test]
    public void Response_of_validation_keeps_codes_explicit_of_templates()
    {
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["series"] = ["La serie indicada no es válida."]
        })
        { Status = StatusCodes.Status400BadRequest, Title = AppResponseMessages.Error.InvalidData };
        problem.Extensions["messageCodes"] = new Dictionary<string, string[]>
        {
            ["series"] = [AppResponseCodes.Messages.DomainTemplates.Message008]
        };
        var context = Context(new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest });

        new ApiResponseFilter().OnResultExecuting(context);
        var response = (ApiResponse<object>)((ObjectResult)context.Result).Value;
        var errors = (IDictionary<string, string[]>)response.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errors["series"], Does.Contain("La serie indicada no es válida."));
            Assert.That(response.MessageCodes["series"], Does.Contain(AppResponseCodes.Messages.DomainTemplates.Message008));
            Assert.That(response.ErrorCode, Is.EqualTo("400"));
        }
    }
    private static ResultExecutingContext Context(IActionResult result)
    {
        var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        return new ResultExecutingContext(action, [], result, new object());
    }
}