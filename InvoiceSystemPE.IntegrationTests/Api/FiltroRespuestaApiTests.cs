using InvoiceSystemPE.WebAPI.Respuestas;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>Verifica que el envoltorio conserve descargas y metadatos de autorización.</summary>
[TestFixture]
public sealed class FiltroRespuestaApiTests
{
    /// <summary>Las descargas y las respuestas sin contenido no se envuelven.</summary>
    [Test]
    public void Descarga_y_respuesta_sin_contenido_permanecen_intactas()
    {
        IActionResult[] resultados = [new FileContentResult([1, 2, 3], "application/pdf"), new NoContentResult()];
        foreach (var resultado in resultados)
        {
            var contexto = Contexto(resultado);
            new FiltroRespuestaApi().OnResultExecuting(contexto);
            Assert.That(contexto.Result, Is.SameAs(resultado));
        }
    }

    /// <summary>El indicador de MFA sobrevive al envolver el rechazo de autorización.</summary>
    [Test]
    public void Error_de_reautenticacion_conserva_el_indicador_mfa()
    {
        var problema = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Confirma tu identidad." };
        problema.Extensions["codigo"] = "reautenticacion-requerida";
        problema.Extensions["requiereCodigo"] = true;
        var contexto = Contexto(new ObjectResult(problema) { StatusCode = StatusCodes.Status403Forbidden });
        new FiltroRespuestaApi().OnResultExecuting(contexto);
        var respuesta = (ApiResponse<object>)((ObjectResult)contexto.Result).Value;
        var metadata = (Dictionary<string, object>)respuesta.Metadata;

        Assert.That(respuesta.Status, Is.False);
        Assert.That(respuesta.ErrorCode, Is.EqualTo("reautenticacion-requerida"));
        Assert.That(metadata["requiereCodigo"], Is.EqualTo(true));
    }

    private static ResultExecutingContext Contexto(IActionResult resultado)
    {
        var accion = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        return new ResultExecutingContext(accion, [], resultado, new object());
    }
}