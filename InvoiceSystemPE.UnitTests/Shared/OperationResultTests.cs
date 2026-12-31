using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.UnitTests.Shared;

/// <summary>Verifica los códigos estables de los resultados de operación.</summary>
[TestFixture]
public sealed class OperationResultTests
{
    /// <summary>Las plantillas fiscales preservan el formato numérico de cada cultura.</summary>
    [TestCase("es-PE")]
    [TestCase("en-US")]
    public void Templates_of_documents_keep_format_of_amounts(string cultureName)
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo(cultureName);
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
            decimal percentage = 12.5m;
            decimal amount = 1234.56m;
            decimal total = 1359.56m;
            decimal? optionalAmount = amount;
            var date = "21/12/2026";
            var currency = "PEN";
            var number = "F001-123";
            var code = "037";
            var account = "123456789";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.AdvanceDeducted, number, date, currency, amount), Is.EqualTo($"Anticipo deducido: {number} del {date} por {currency} {amount:0.00}"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.ExchangeRate, "3.750"), Is.EqualTo("Tipo de cambio: 3.750"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.PrintedDocument, "Factura electrónica"), Is.EqualTo("Representación impresa de la Factura electrónica"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.Observations, "Entrega"), Is.EqualTo("Observaciones: Entrega"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.Hash, "abc"), Is.EqualTo("Hash: abc"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.DetractionDetails, code, percentage, optionalAmount, account), Is.EqualTo($"Bien o servicio: {code} · {percentage:0.##} % · Detracción S/ {optionalAmount:0.00} · Cuenta Banco de la Nación {account}"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.PerceptionDetails, percentage, amount, total), Is.EqualTo($"Percepción {percentage:0.##} %: S/ {amount:0.00} · Total a cobrar con percepción: S/ {total:0.00}"));
                Assert.That(string.Format(culture, AppResponseMessages.DocumentNotices.RetentionDetails, percentage, currency, optionalAmount, total), Is.EqualTo($"Retención del IGV {percentage:0.##} %: {currency} {optionalAmount:0.00} (base {currency} {total:0.00})"));
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Los errores no exponen valores predeterminados de tipos por valor.</summary>
    [Test]
    public void Error_boolean_serializes_value_as_null()
    {
        var result = ApiResponse<bool>.Forbidden(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        var json = System.Text.Json.JsonSerializer.SerializeToElement(result, System.Text.Json.JsonSerializerOptions.Web);

        Assert.That(json.GetProperty("value").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    /// <summary>Un resultado de validación conserva el contrato JSON de errores por campo.</summary>
    [Test]
    public void Result_of_validation_serializes_metadata_by_field()
    {
        var result = ApiResponse<object>.Invalid("code", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        var json = System.Text.Json.JsonSerializer.SerializeToElement(result, System.Text.Json.JsonSerializerOptions.Web);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("400"));
            Assert.That(json.GetProperty("metadata").GetProperty("code")[0].GetString(), Is.EqualTo(AppResponseMessages.Product.InvalidCode));
            Assert.That(json.GetProperty("messageCodes").GetProperty("code")[0].GetString(), Is.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
            Assert.That(json.TryGetProperty("success", out _), Is.False);
        }
    }

    /// <summary>Combina códigos explícitos y códigos de textos fijos sin sustituir los explícitos.</summary>
    [Test]
    public void Invalid_keeps_codes_of_field()
    {
        var errors = new ValidationErrors();
        errors.AddError("code", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        errors["description"] = AppResponseMessages.Product.InvalidDescription;

        var result = ApiResponse<object>.Invalid(errors);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.MessageCodes["code"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
            Assert.That(result.MessageCodes["description"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidDescription));
        }
    }

    /// <summary>El código general identifica el resumen y el específico identifica el error del campo.</summary>
    [Test]
    public void Invalid_with_a_field_separates_code_general_and_code_of_field()
    {
        var result = ApiResponse<object>.Invalid("code", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Message, Is.EqualTo(AppResponseMessages.Error.InvalidData));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Error.InvalidData));
            Assert.That(result.MessageCodes["code"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
        }
    }
    /// <summary>Al reemplazar un mensaje dinámico se conserva el último código y no el anterior.</summary>
    [Test]
    public void Replace_error_updates_the_code_of_field()
    {
        var errors = new ValidationErrors();
        errors.SetError("series", AppResponseMessages.Dynamic.SeriesNotConfigured("F001"), AppResponseCodes.Messages.Dynamic.SeriesNotConfigured);
        errors.SetError("series", AppResponseMessages.Dynamic.SeriesInactive("F001"), AppResponseCodes.Messages.Dynamic.SeriesInactive);

        var result = ApiResponse<object>.Invalid(errors);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.FieldErrors["series"], Is.EqualTo(AppResponseMessages.Dynamic.SeriesInactive("F001")));
            Assert.That(result.MessageCodes["series"], Has.One.EqualTo(AppResponseCodes.Messages.Dynamic.SeriesInactive));
        }
    }
    /// <summary>Los errores con texto catalogado conservan su código al crear el resultado.</summary>
    [Test]
    public void Conflict_recognizes_code_of_message_fixed()
    {
        var result = ApiResponse<object>.Conflict(AppResponseMessages.Availability.PlanConsultationFailed);

        Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Availability.PlanConsultationFailed));
    }
}