using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.UnitTests.Comun;

/// <summary>Verifica los códigos estables de los resultados de operación.</summary>
[TestFixture]
public sealed class OperationResultTests
{
    /// <summary>Las plantillas fiscales preservan el formato numérico de cada cultura.</summary>
    [TestCase("es-PE")]
    [TestCase("en-US")]
    public void Plantillas_de_documentos_conservan_formato_de_importes(string nombreCultura)
    {
        var cultura = System.Globalization.CultureInfo.GetCultureInfo(nombreCultura);
        var previo = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = cultura;
            decimal porcentaje = 12.5m;
            decimal monto = 1234.56m;
            decimal total = 1359.56m;
            decimal? montoOpcional = monto;
            var fecha = "21/12/2026";
            var moneda = "PEN";
            var numero = "F001-123";
            var codigo = "037";
            var cuenta = "123456789";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.AdvanceDeducted, numero, fecha, moneda, monto), Is.EqualTo($"Anticipo deducido: {numero} del {fecha} por {moneda} {monto:0.00}"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.ExchangeRate, "3.750"), Is.EqualTo("Tipo de cambio: 3.750"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.PrintedDocument, "Factura electrónica"), Is.EqualTo("Representación impresa de la Factura electrónica"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.Observations, "Entrega"), Is.EqualTo("Observaciones: Entrega"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.Hash, "abc"), Is.EqualTo("Hash: abc"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.DetractionDetails, codigo, porcentaje, montoOpcional, cuenta), Is.EqualTo($"Bien o servicio: {codigo} · {porcentaje:0.##} % · Detracción S/ {montoOpcional:0.00} · Cuenta Banco de la Nación {cuenta}"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.PerceptionDetails, porcentaje, monto, total), Is.EqualTo($"Percepción {porcentaje:0.##} %: S/ {monto:0.00} · Total a cobrar con percepción: S/ {total:0.00}"));
                Assert.That(string.Format(cultura, AppResponseMessages.DocumentNotices.RetentionDetails, porcentaje, moneda, montoOpcional, total), Is.EqualTo($"Retención del IGV {porcentaje:0.##} %: {moneda} {montoOpcional:0.00} (base {moneda} {total:0.00})"));
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previo;
        }
    }

    /// <summary>Los errores no exponen valores predeterminados de tipos por valor.</summary>
    [Test]
    public void Error_booleano_serializa_value_como_null()
    {
        var resultado = ApiResponse<bool>.Forbidden(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        var json = System.Text.Json.JsonSerializer.SerializeToElement(resultado, System.Text.Json.JsonSerializerOptions.Web);

        Assert.That(json.GetProperty("value").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    /// <summary>Un resultado de validación conserva el contrato JSON de errores por campo.</summary>
    [Test]
    public void Resultado_de_validacion_serializa_metadatos_por_campo()
    {
        var resultado = ApiResponse<object>.Invalid("codigo", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        var json = System.Text.Json.JsonSerializer.SerializeToElement(resultado, System.Text.Json.JsonSerializerOptions.Web);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(json.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(json.GetProperty("errorCode").GetString(), Is.EqualTo("400"));
            Assert.That(json.GetProperty("metadata").GetProperty("codigo")[0].GetString(), Is.EqualTo(AppResponseMessages.Product.InvalidCode));
            Assert.That(json.GetProperty("messageCodes").GetProperty("codigo")[0].GetString(), Is.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
            Assert.That(json.TryGetProperty("exito", out _), Is.False);
        }
    }

    /// <summary>Combina códigos explícitos y códigos de textos fijos sin sustituir los explícitos.</summary>
    [Test]
    public void Invalido_conserva_codigos_de_campo()
    {
        var errores = new ValidationErrors();
        errores.AddError("codigo", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        errores["descripcion"] = AppResponseMessages.Product.InvalidDescription;

        var resultado = ApiResponse<object>.Invalid(errores);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.MessageCodes["codigo"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
            Assert.That(resultado.MessageCodes["descripcion"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidDescription));
        }
    }

    /// <summary>El código general identifica el resumen y el específico identifica el error del campo.</summary>
    [Test]
    public void Invalido_con_un_campo_separa_codigo_general_y_codigo_del_campo()
    {
        var resultado = ApiResponse<object>.Invalid("codigo", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Message, Is.EqualTo(AppResponseMessages.Error.InvalidData));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Error.InvalidData));
            Assert.That(resultado.MessageCodes["codigo"], Has.One.EqualTo(AppResponseCodes.Messages.Product.InvalidCode));
        }
    }
    /// <summary>Al reemplazar un mensaje dinámico se conserva el último código y no el anterior.</summary>
    [Test]
    public void Reemplazar_error_actualiza_el_codigo_del_campo()
    {
        var errores = new ValidationErrors();
        errores.SetError("serie", AppResponseMessages.Dynamic.SeriesNotConfigured("F001"), AppResponseCodes.Messages.Dynamic.SeriesNotConfigured);
        errores.SetError("serie", AppResponseMessages.Dynamic.SeriesInactive("F001"), AppResponseCodes.Messages.Dynamic.SeriesInactive);

        var resultado = ApiResponse<object>.Invalid(errores);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.FieldErrors["serie"], Is.EqualTo(AppResponseMessages.Dynamic.SeriesInactive("F001")));
            Assert.That(resultado.MessageCodes["serie"], Has.One.EqualTo(AppResponseCodes.Messages.Dynamic.SeriesInactive));
        }
    }
    /// <summary>Los errores con texto catalogado conservan su código al crear el resultado.</summary>
    [Test]
    public void Conflicto_reconoce_codigo_del_mensaje_fijo()
    {
        var resultado = ApiResponse<object>.Conflict(AppResponseMessages.Availability.PlanConsultationFailed);

        Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Availability.PlanConsultationFailed));
    }
}