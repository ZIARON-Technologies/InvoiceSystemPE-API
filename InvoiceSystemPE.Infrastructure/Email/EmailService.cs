using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Arma el mensaje con su plantilla, en el idioma del destinatario, y lo entrega por el medio configurado. Los
/// textos salen de la base (área <c>email</c>); si no se pueden leer, el correo sale en español.
/// </summary>
public sealed class EmailService(IEmailTemplateRenderer templates, IEmailSender submission, IServiceScopeFactory scopes) : IEmailService
{
    /// <summary>
    /// Indica si hay un medio de envío configurado.
    /// </summary>
    public bool Available => submission.Available;

    /// <summary>
    /// Arma y envía el correo.
    /// </summary>
    /// <param name="message">Mensaje con sus datos y el idioma del destinatario.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que termina al entregar el correo.</returns>
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var texts = await TextsAsync(message.Language, cancellationToken);
        await submission.SendAsync(templates.Build(message, texts), cancellationToken);
    }

    /// <summary>
    /// Textos del área de correos en el idioma pedido.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma del destinatario.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos, o <c>null</c> si no hay base o el idioma no está disponible.</returns>
    private async Task<IReadOnlyDictionary<string, string>> TextsAsync(string language, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var repository = scope.ServiceProvider.GetService<ITextRepository>();
        if (repository is null)
        {
            return null;
        }

        try
        {
            var languages = await repository.GetLanguagesAsync(cancellationToken);
            var code = LanguageCodes.Match(language, languages.Select(l => l.Code))
                ?? languages.FirstOrDefault(l => l.IsDefault)?.Code
                ?? LanguageCodes.Default;

            return (await repository.GetTextsAsync(code, TextAreas.Email, cancellationToken))?.Texts;
        }
        catch (InvalidOperationException)
        {
            // Sin base de datos (por ejemplo, en pruebas o al arrancar) el correo sale con los textos en español.
            return null;
        }
    }
}