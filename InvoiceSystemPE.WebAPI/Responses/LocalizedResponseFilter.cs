using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Responses;

/// <summary>
/// Traduce los mensajes de las respuestas al idioma que pide el cliente en <c>Accept-Language</c> (el frontend manda
/// el idioma del perfil, así el cambio es inmediato). Los textos salen de la base; si un mensaje lleva datos
/// insertados o no tiene traducción, queda como está.
/// </summary>
public sealed class LocalizedResponseFilter(ITextService texts, IRequestLanguage requestLanguage, ILogger<LocalizedResponseFilter> logger) : IAsyncAlwaysRunResultFilter
{
    /// <summary>
    /// Traduce el mensaje general y el de cada campo antes de escribir la respuesta.
    /// </summary>
    /// <param name="context">Contexto del resultado.</param>
    /// <param name="next">Siguiente paso del pipeline.</param>
    /// <returns>Una tarea que termina al escribir la respuesta.</returns>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult { Value: IApiResponse response })
        {
            try
            {
                var cancellationToken = context.HttpContext.RequestAborted;
                await TranslateAsync(response, await requestLanguage.GetAsync(cancellationToken), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Si los textos no se pueden leer (por ejemplo, sin base de datos), la respuesta sale en español.
                logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message062);
            }
        }

        await next();
    }

    /// <summary>
    /// Traduce el mensaje general y el de cada campo de la respuesta.
    /// </summary>
    /// <param name="response">Respuesta de la API.</param>
    /// <param name="language">Idioma de destino.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al traducir.</returns>
    private async Task TranslateAsync(IApiResponse response, string language, CancellationToken cancellationToken)
    {
        response.Message = await texts.TranslateAsync(language, response.MessageCode, response.Message, cancellationToken);
        if (response.MessageCodes is not { Count: > 0 } codes)
        {
            return;
        }

        switch (response.Metadata)
        {
            case IReadOnlyDictionary<string, string> single:
                var translated = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var (field, message) in single)
                {
                    translated[field] = await TranslateFieldAsync(language, codes, field, 0, message, cancellationToken);
                }

                response.Metadata = translated;
                break;
            case IReadOnlyDictionary<string, string[]> multiple:
                var translatedLists = new Dictionary<string, string[]>(StringComparer.Ordinal);
                foreach (var (field, messages) in multiple)
                {
                    var list = new string[messages.Length];
                    for (var i = 0; i < messages.Length; i++)
                    {
                        list[i] = await TranslateFieldAsync(language, codes, field, i, messages[i], cancellationToken);
                    }

                    translatedLists[field] = list;
                }

                response.Metadata = translatedLists;
                break;
        }
    }

    /// <summary>
    /// Traduce el mensaje de un campo con su código, si lo tiene.
    /// </summary>
    /// <param name="language">Idioma de destino.</param>
    /// <param name="codes">Códigos de los mensajes por campo.</param>
    /// <param name="field">Campo.</param>
    /// <param name="index">Posición del mensaje en el campo.</param>
    /// <param name="message">Mensaje en español.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje traducido, o el original.</returns>
    private Task<string> TranslateFieldAsync(string language, IReadOnlyDictionary<string, string[]> codes, string field, int index, string message, CancellationToken cancellationToken)
    {
        return codes.TryGetValue(field, out var fieldCodes) && fieldCodes.Length > 0
            ? texts.TranslateAsync(language, fieldCodes[Math.Min(index, fieldCodes.Length - 1)], message, cancellationToken)
            : Task.FromResult(message);
    }
}