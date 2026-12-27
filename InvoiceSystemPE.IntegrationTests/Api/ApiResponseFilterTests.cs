using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.WebAPI.Respuestas;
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
    public void Modelos_de_catalogo_conservan_su_forma_json()
    {
        var opcion = new InvoiceSystemPE.Application.Comun.OpcionCatalogo("01", "Factura");
        var destino = new InvoiceSystemPE.Application.Comun.DestinoRespuesta("cliente@ejemplo.pe");
        var producto = new InvoiceSystemPE.Application.Catalogos.ProductoCatalogo("123", "Producto");
        var validacion = new InvoiceSystemPE.Application.Catalogos.ValidacionProducto("123", true, "Producto");
        var ubigeo = new InvoiceSystemPE.Application.Catalogos.UbigeoCatalogo("150101", "Lima", "Lima", "Lima");
        var catalogo = new InvoiceSystemPE.Application.Catalogos.CatalogoDetalle("01", "Tipos", [new("01", "Factura", null, null)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(JsonSerializer.Serialize(opcion, JsonOptions), Is.EqualTo("{\"codigo\":\"01\",\"nombre\":\"Factura\"}"));
            Assert.That(JsonSerializer.Serialize(destino, JsonOptions), Is.EqualTo("{\"destino\":\"cliente@ejemplo.pe\"}"));
            Assert.That(JsonSerializer.Serialize(producto, JsonOptions), Is.EqualTo("{\"codigo\":\"123\",\"descripcion\":\"Producto\"}"));
            Assert.That(JsonSerializer.Serialize(validacion, JsonOptions), Is.EqualTo("{\"codigo\":\"123\",\"esValido\":true,\"descripcion\":\"Producto\"}"));
            Assert.That(JsonSerializer.Serialize(ubigeo, JsonOptions), Is.EqualTo("{\"codigo\":\"150101\",\"departamento\":\"Lima\",\"provincia\":\"Lima\",\"distrito\":\"Lima\"}"));
            Assert.That(JsonSerializer.Serialize(catalogo, JsonOptions), Is.EqualTo("{\"numero\":\"01\",\"nombre\":\"Tipos\",\"items\":[{\"codigo\":\"01\",\"descripcion\":\"Factura\",\"vigenteDesde\":null,\"vigenteHasta\":null}]}"));
        }
    }
    /// <summary>La reautenticación sin sesión devuelve un mensaje y código reconocibles.</summary>
    [Test]
    public async Task Reautenticacion_sin_sesion_incluye_mensaje_y_codigo()
    {
        var controlador = new InvoiceSystemPE.WebAPI.Controllers.SeguridadCuentaController(null, null)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var resultado = await controlador.Reautenticar(null, CancellationToken.None);
        var contexto = Contexto(resultado);
        new ApiResponseFilter().OnResultExecuting(contexto);
        var respuesta = (ApiResponse<InvoiceSystemPE.Application.Autenticacion.TokenReautenticado>)((ObjectResult)contexto.Result).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((ObjectResult)contexto.Result).StatusCode, Is.EqualTo(StatusCodes.Status401Unauthorized));
            Assert.That(respuesta.Message, Is.EqualTo(AppResponseMessages.Authentication.SessionExpired));
            Assert.That(respuesta.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SessionExpired));
        }
    }
    /// <summary>Las descargas y las respuestas sin contenido no se envuelven.</summary>
    [Test]
    public void Descarga_y_respuesta_sin_contenido_permanecen_intactas()
    {
        IActionResult[] resultados = [new FileContentResult([1, 2, 3], "application/pdf"), new NoContentResult(), new StatusCodeResult(StatusCodes.Status205ResetContent)];
        foreach (var resultado in resultados)
        {
            var contexto = Contexto(resultado);
            new ApiResponseFilter().OnResultExecuting(contexto);
            Assert.That(contexto.Result, Is.SameAs(resultado));
        }
    }

    /// <summary>Una respuesta creada sin cuerpo recibe el mensaje de la operación sin cambiar el estado.</summary>
    [Test]
    public void Exito_sin_cuerpo_incluye_mensaje_y_mantiene_estado()
    {
        var contexto = Contexto(new StatusCodeResult(StatusCodes.Status201Created));

        new ApiResponseFilter().OnResultExecuting(contexto);
        var resultado = (ObjectResult)contexto.Result;
        var respuesta = (ApiResponse<object>)resultado.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.StatusCode, Is.EqualTo(StatusCodes.Status201Created));
            Assert.That(respuesta.Message, Is.EqualTo(AppResponseMessages.Success.Operation));
            Assert.That(respuesta.Value, Is.Null);
        }
    }

    /// <summary>Un desafío MFA mantiene el mensaje preparado por Application.</summary>
    [Test]
    public void Inicio_con_desafio_usa_mensaje_de_verificacion()
    {
        var respuesta = ApiResponse<object>.Ok(new { desafio = true }, AppResponseMessages.Authentication.SecondFactorRequired, AppResponseCodes.Messages.Authentication.SecondFactorRequired);
        var resultado = new ObjectResult(respuesta) { StatusCode = StatusCodes.Status202Accepted };
        var contexto = Contexto(resultado);

        new ApiResponseFilter().OnResultExecuting(contexto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(contexto.Result, Is.SameAs(resultado));
            Assert.That(respuesta.Message, Is.EqualTo(AppResponseMessages.Authentication.SecondFactorRequired));
            Assert.That(respuesta.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SecondFactorRequired));
        }
    }

    /// <summary>Una respuesta ya envuelta no se vuelve a envolver si el valor tiene otro tipo.</summary>
    [Test]
    public void Respuesta_tipificada_no_se_envuelve_nuevamente()
    {
        var respuesta = new ApiResponse<string>(true, "dato", AppResponseMessages.Success.Query);
        var resultado = new OkObjectResult(respuesta);
        var contexto = Contexto(resultado);

        new ApiResponseFilter().OnResultExecuting(contexto);

        Assert.That(contexto.Result, Is.SameAs(resultado));
    }

    /// <summary>El indicador de MFA sobrevive al envolver el rechazo de autorización.</summary>
    [Test]
    public void Error_de_reautenticacion_conserva_el_indicador_mfa()
    {
        var problema = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Confirma tu identidad." };
        problema.Extensions["codigo"] = "reautenticacion-requerida";
        problema.Extensions["requiereCodigo"] = true;
        var contexto = Contexto(new ObjectResult(problema) { StatusCode = StatusCodes.Status403Forbidden });
        new ApiResponseFilter().OnResultExecuting(contexto);
        var respuesta = (ApiResponse<object>)((ObjectResult)contexto.Result).Value;
        var metadata = (Dictionary<string, object>)respuesta.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.Status, Is.False);
            Assert.That(respuesta.ErrorCode, Is.EqualTo("reautenticacion-requerida"));
            Assert.That(metadata["requiereCodigo"], Is.True);
        }
    }

    /// <summary>El código trazable complementa al código de error sin modificarlo.</summary>
    [Test]
    public void Respuesta_con_mensaje_catalogado_conserva_codigo_de_error_y_agrega_codigo_de_mensaje()
    {
        var respuesta = new ApiResponse<object>(false, null, AppResponseMessages.Authentication.InvalidCredentials, "401");
        var json = JsonSerializer.SerializeToElement(respuesta, JsonOptions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(json.GetProperty("message").GetString(), Is.EqualTo(AppResponseMessages.Authentication.InvalidCredentials));
            Assert.That(json.GetProperty("messageCode").GetString(), Is.EqualTo("Authentication.InvalidCredentials"));
        }
    }

    /// <summary>Las pasarelas conservan su respuesta vacía y omiten las páginas de estado.</summary>
    [Test]
    public void Notificaciones_de_pasarela_conservan_su_respuesta()
    {
        var resultado = new OkResult();
        var contexto = Contexto(resultado);
        contexto.ActionDescriptor.EndpointMetadata = [new SkipStatusCodePagesAttribute()];

        new ApiResponseFilter().OnResultExecuting(contexto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(contexto.Result, Is.SameAs(resultado));
            Assert.That(typeof(WebAPI.Controllers.NotificacionesCulqiController).GetCustomAttribute<SkipStatusCodePagesAttribute>(), Is.Not.Null);
            Assert.That(typeof(WebAPI.Controllers.NotificacionesIzipayController).GetCustomAttribute<SkipStatusCodePagesAttribute>(), Is.Not.Null);
        }
    }

    /// <summary>Un texto externo desconocido no recibe un código inventado.</summary>
    [Test]
    public void Respuesta_con_mensaje_externo_no_inventa_codigo_de_mensaje()
    {
        var respuesta = new ApiResponse<object>(false, null, "Mensaje externo no catalogado.", "502");
        var json = JsonSerializer.SerializeToElement(respuesta, JsonOptions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("502"));
            Assert.That(json.TryGetProperty("messageCode", out _), Is.False);
        }
    }
    /// <summary>El filtro conserva el mensaje y código preparados por Application.</summary>
    [Test]
    public void Respuesta_correcta_conserva_mensaje_de_application()
    {
        var respuesta = ApiResponse<string>.Ok("uno", AppResponseMessages.Operations.ProductsListed, AppResponseCodes.Messages.Operations.ProductsListed);
        var resultado = new OkObjectResult(respuesta);
        var contexto = Contexto(resultado);

        new ApiResponseFilter().OnResultExecuting(contexto);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(contexto.Result, Is.SameAs(resultado));
            Assert.That(respuesta.Message, Is.EqualTo(AppResponseMessages.Operations.ProductsListed));
            Assert.That(respuesta.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Operations.ProductsListed));
            Assert.That(respuesta.ErrorCode, Is.Null);
        }
    }
    /// <summary>Los controladores no vuelven a definir mensajes que pertenecen a Application.</summary>
    [Test]
    public void Controladores_no_declaran_mensajes_de_operacion()
    {
        var acciones = typeof(WebAPI.Program).Assembly.GetTypes()
            .Where(tipo => typeof(ControllerBase).IsAssignableFrom(tipo))
            .SelectMany(tipo => tipo.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(metodo => metodo.GetCustomAttributes().Any(atributo => atributo.GetType().Name == "ApiResponseMessageAttribute"))
            .Select(metodo => $"{metodo.DeclaringType?.Name}.{metodo.Name}")
            .ToArray();

        Assert.That(acciones, Is.Empty);
    }
    /// <summary>Los endpoints JSON documentan ApiResponse; las descargas y respuestas vacías tienen contratos propios.</summary>
    [Test]
    public void Endpoints_json_documentan_respuesta_o_mensaje()
    {
        var excepciones = new HashSet<string>(StringComparer.Ordinal)
        {
            "AuthController.CerrarSesion",
            "AuthController.CambiarClave",
            "AuthController.RestablecerClaveConCodigo",
            "AuthController.ConfirmarCorreoConCodigo",
            "AuthController.ConfirmarCorreo",
            "AuthController.RestablecerClave",
            "ComprobantesCompartidosController.DescargarPdf",
            "ComprobantesController.DescargarXml",
            "ComprobantesController.DescargarCdr",
            "ComprobantesController.GenerarPdf",
            "ComprobantesController.RevocarEnlaceCompartido",
            "ComprobantesController.DescargarMasivo",
            "EmpresasController.Salir",
            "EmpresasController.Desactivar",
            "GuiasRemisionController.DescargarXml",
            "GuiasRemisionController.DescargarCdr",
            "GuiasRemisionController.GenerarPdf",
            "NotificacionesCulqiController.Recibir",
            "NotificacionesIzipayController.Recibir",
            "PanelController.ExportarVentas",
            "PanelController.ExportarSire",
            "PlataformaVouchersController.Descargar",
            "WebhooksController.Eliminar",
            "ComprobantesPublicosV1Controller.DescargarXml",
            "ComprobantesPublicosV1Controller.DescargarCdr",
            "ComprobantesPublicosV1Controller.GenerarPdf",
            "GuiasRemisionPublicasV1Controller.DescargarXml",
            "GuiasRemisionPublicasV1Controller.DescargarCdr",
            "GuiasRemisionPublicasV1Controller.GenerarPdf",
        };
        var incompletos = typeof(WebAPI.Program).Assembly.GetTypes()
            .Where(tipo => typeof(ControllerBase).IsAssignableFrom(tipo))
            .SelectMany(tipo => tipo.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(metodo => metodo.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any() &&
                !metodo.GetCustomAttributes<ProducesResponseTypeAttribute>().Any(respuesta =>
                    respuesta.StatusCode is 204 or 205 ||
                    respuesta.StatusCode is >= 200 and < 300 && respuesta.Type is { IsGenericType: true } tipo &&
                    tipo.GetGenericTypeDefinition() == typeof(ApiResponse<>)))
            .Select(metodo => $"{metodo.DeclaringType?.Name}.{metodo.Name}")
            .Where(nombre => !excepciones.Contains(nombre))
            .ToArray();

        Assert.That(incompletos, Is.Empty);
    }

    /// <summary>Al preparar un fallo de autenticación se conservan el estado y el código de error.</summary>
    [Test]
    public void Error_de_autenticacion_conserva_estado_y_codigo()
    {
        var origen = ApiResponse<InvoiceSystemPE.Application.Autenticacion.Sesion>.AuthenticationFailure(InvoiceSystemPE.Application.Autenticacion.ErrorAutenticacion.SesionReemplazada);
        var resultado = origen.ConvertAuthenticationFailure<object>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.HttpStatusCode, Is.EqualTo(401));
            Assert.That(resultado.ErrorCode, Is.EqualTo(AppResponseCodes.SessionReplacedError));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Authentication.SessionReplaced));
            Assert.That(resultado.AuthenticationError, Is.EqualTo(origen.AuthenticationError));
        }
    }
    /// <summary>El código explícito distingue mensajes iguales usados en contextos diferentes.</summary>
    [Test]
    public void Exito_con_texto_ambiguo_conserva_codigo_explicito()
    {
        var respuesta = ApiResponse<bool>.Ok(true, AppResponseMessages.SharedErrors.OperatorUnavailable, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        var resultado = new OkObjectResult(respuesta);
        var contexto = Contexto(resultado);

        new ApiResponseFilter().OnResultExecuting(contexto);

        Assert.That(respuesta.MessageCode, Is.EqualTo(AppResponseCodes.Messages.SharedErrors.OperatorUnavailable));
    }
    /// <summary>Los errores de campo conservan sus mensajes y exponen códigos trazables.</summary>
    [Test]
    public void Respuesta_de_validacion_conserva_detalles_y_agrega_codigos_por_campo()
    {
        var problema = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["codigo"] = [AppResponseMessages.Product.InvalidCode]
        })
        { Status = StatusCodes.Status400BadRequest, Title = AppResponseMessages.Error.InvalidData };
        var contexto = Contexto(new ObjectResult(problema) { StatusCode = StatusCodes.Status400BadRequest });

        new ApiResponseFilter().OnResultExecuting(contexto);
        var respuesta = (ApiResponse<object>)((ObjectResult)contexto.Result).Value;
        var errores = (IDictionary<string, string[]>)respuesta.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.ErrorCode, Is.EqualTo("400"));
            Assert.That(errores["codigo"], Does.Contain(AppResponseMessages.Product.InvalidCode));
            Assert.That(respuesta.MessageCodes["codigo"], Does.Contain("Product.InvalidCode"));
        }
    }
    /// <summary>Un texto compartido entre categorías no recibe un código arbitrario.</summary>
    [Test]
    public void Mensaje_ambiguo_solo_usa_un_codigo_proporcionado_expresamente()
    {
        var implicita = new ApiResponse<object>(false, null, AppResponseMessages.SharedErrors.OperatorUnavailable, "403");
        var explicita = new ApiResponse<object>(false, null, AppResponseMessages.SharedErrors.OperatorUnavailable, "403", messageCode: AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(implicita.MessageCode, Is.Null);
            Assert.That(explicita.MessageCode, Is.EqualTo("SharedErrors.OperatorUnavailable"));
        }
    }
    /// <summary>Cada mensaje fijo tiene un código correspondiente en el catálogo.</summary>
    [Test]
    public void Catalogo_de_codigos_cubre_todos_los_mensajes_fijos()
    {
        var faltantes = new List<string>();
        foreach (var categoria in typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public))
        {
            var campos = categoria.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(campo => campo.IsLiteral && campo.FieldType == typeof(string));
            var codigos = typeof(AppResponseCodes.Messages).GetNestedType(categoria.Name, BindingFlags.Public);
            foreach (var campo in campos)
            {
                var codigo = codigos?.GetField(campo.Name, BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue();
                if (!Equals(codigo, $"{categoria.Name}.{campo.Name}"))
                {
                    faltantes.Add($"{categoria.Name}.{campo.Name}");
                }
            }
        }

        Assert.That(faltantes, Is.Empty, "Cada mensaje fijo debe tener un código estable.");
    }
    /// <summary>Los códigos explícitos de mensajes dinámicos llegan junto a los errores de campo.</summary>
    [Test]
    public void Respuesta_de_validacion_conserva_codigos_explicitos_de_plantillas()
    {
        var problema = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["serie"] = ["La serie indicada no es válida."]
        })
        { Status = StatusCodes.Status400BadRequest, Title = AppResponseMessages.Error.InvalidData };
        problema.Extensions["messageCodes"] = new Dictionary<string, string[]>
        {
            ["serie"] = [AppResponseCodes.Messages.DomainTemplates.Message008]
        };
        var contexto = Contexto(new ObjectResult(problema) { StatusCode = StatusCodes.Status400BadRequest });

        new ApiResponseFilter().OnResultExecuting(contexto);
        var respuesta = (ApiResponse<object>)((ObjectResult)contexto.Result).Value;
        var errores = (IDictionary<string, string[]>)respuesta.Metadata;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errores["serie"], Does.Contain("La serie indicada no es válida."));
            Assert.That(respuesta.MessageCodes["serie"], Does.Contain(AppResponseCodes.Messages.DomainTemplates.Message008));
            Assert.That(respuesta.ErrorCode, Is.EqualTo("400"));
        }
    }
    private static ResultExecutingContext Contexto(IActionResult resultado)
    {
        var accion = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        return new ResultExecutingContext(accion, [], resultado, new object());
    }
}