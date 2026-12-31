using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Validation;
using InvoiceSystemPE.UnitTests.Seed;

namespace InvoiceSystemPE.UnitTests.Validation;

/// <summary>
/// Pruebas de document validator.
/// </summary>
[TestFixture]
public class DocumentValidatorTests
{

    /// <summary>
    /// Almacena el estado asociado a Igv18.
    /// </summary>
    private static readonly CalculationParameters Igv18 = new(IgvPercentage: 18m, IcbperPerBag: 0.50m);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static Company ValidCompany()
    {
        return new()
        {
            Ruc = "20123456786",
            LegalName = "EMPRESA DE PRUEBA S.A.C.",
            Address = "AV. LOS OLIVOS 123",
            Department = "LIMA",
            Province = "LIMA",
            District = "MIRAFLORES",
            Ubigeo = "150122"
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="quantity">Valor de entrada 'quantity'.</param>
    /// <param name="price">Valor de entrada 'price'.</param>
    /// <param name="affectation">Valor de entrada 'affectation'.</param>
    /// <param name="sunatCode">Valor de entrada 'sunatCode'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SaleLine Line(decimal quantity, decimal price, string affectation = IgvAffectationType.Taxable, string sunatCode = null)
    {
        return new(new SaleItem(quantity, price, affectation), "Producto de prueba", SunatProductCode: sunatCode);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="lines">Valor de entrada 'lines'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Document Invoice(params SaleLine[] lines)
    {
        var document = new Document
        {
            DocumentType = DocumentType.Invoice,
            Series = "F001",
            Number = 1,
            IssueDate = new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified),
            CustomerDocumentType = IdentityDocumentType.Ruc,
            CustomerDocumentNumber = "20987654326",
            CustomerName = "CLIENTE DE PRUEBA S.A."
        };
        CalculatedDocument.Apply(document, lines.Length > 0 ? lines : [Line(1, 118.00m)], Igv18);

        return document;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="price">Valor de entrada 'price'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Document Receipt(decimal price = 50.00m)
    {
        var document = Invoice(Line(1, price));
        document.DocumentType = DocumentType.Receipt;
        document.Series = "B001";
        document.CustomerDocumentType = IdentityDocumentType.WithoutDocument;
        document.CustomerDocumentNumber = "-";
        document.CustomerName = "CLIENTES VARIOS";

        return document;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static List<string> Fields(Document document, Company company = null)
    {
        return [.. DocumentValidator.Validate(document, company ?? ValidCompany()).Select(e => e.Field)];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_invoice_and_one_receipt_well_formed_not_have_errors()
    {
        var mixed = Invoice(
            Line(2, 59.00m, sunatCode: "10101502"),
            Line(1, 50.00m, IgvAffectationType.Exempt),
            Line(1, 10.00m, "15"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(DocumentValidator.Validate(Invoice(), ValidCompany()), Is.Empty);
            Assert.That(DocumentValidator.Validate(mixed, ValidCompany()), Is.Empty);
            Assert.That(DocumentValidator.Validate(Receipt(), ValidCompany()), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Returns_all_the_errors_together_with_messages_for_the_user()
    {
        var document = Invoice();
        document.Series = "B001";
        document.Number = 0;
        document.Currency = "XYZ";

        var errors = DocumentValidator.Validate(document, ValidCompany());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errors.Select(e => e.Field), Is.EquivalentTo(["series", "number", "currency"]));
            Assert.That(errors.First(e => e.Field == "series").Message, Does.Contain("empieza con F"));
            Assert.That(errors.First(e => e.Field == "series").MessageCode, Is.EqualTo("DomainTemplates.Message008"));
            Assert.That(errors.First(e => e.Field == "number").MessageCode, Is.EqualTo("DomainValidation.Message029"));
            Assert.That(errors.First(e => e.Field == "currency").MessageCode, Is.EqualTo("DomainTemplates.Message009"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="series">Valor de entrada 'series'.</param>
    /// <param name="valid">Valor de entrada 'valid'.</param>
    [TestCase("F001", true)]
    [TestCase("FA01", true)]
    [TestCase("B001", false)]
    [TestCase("0001", false)]
    [TestCase("F01", false)]
    [TestCase("f001", false)]
    public void The_series_of_the_invoice_starts_with_f(string series, bool valid)
    {
        var document = Invoice();
        document.Series = series;

        Assert.That(Fields(document).Contains("series"), Is.EqualTo(!valid));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Valid_the_data_of_issuer()
    {
        var company = ValidCompany();
        company.Ruc = "20123456789";
        company.Ubigeo = "1501";
        company.EstablishmentCode = "0";

        Assert.That(Fields(Invoice(), company), Is.EquivalentTo(["issuer.ruc", "issuer.ubigeo", "issuer.establishmentCode"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_invoice_requires_a_customer_with_ruc_valid()
    {
        var withDni = Invoice();
        withDni.CustomerDocumentType = IdentityDocumentType.Dni;
        withDni.CustomerDocumentNumber = "12345678";
        var invalidRuc = Invoice();
        invalidRuc.CustomerDocumentNumber = "20987654321";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(withDni), Is.EqualTo(["customer.documentType"]));
            Assert.That(Fields(invalidRuc), Is.EqualTo(["customer.documentNumber"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_receipt_valid_the_document_by_its_type()
    {
        var shortDni = Receipt();
        shortDni.CustomerDocumentType = IdentityDocumentType.Dni;
        shortDni.CustomerDocumentNumber = "1234567";
        var passport = Receipt();
        passport.CustomerDocumentType = IdentityDocumentType.Passport;
        passport.CustomerDocumentNumber = "AB 123456";
        var correctDni = Receipt();
        correctDni.CustomerDocumentType = IdentityDocumentType.Dni;
        correctDni.CustomerDocumentNumber = "12345678";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(shortDni), Is.EqualTo(["customer.documentNumber"]));
            Assert.That(Fields(passport), Is.EqualTo(["customer.documentNumber"]));
            Assert.That(Fields(correctDni), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_receipt_large_must_identify_to_customer()
    {
        var anonymous = Receipt(price: 700.01m);
        var inLimit = Receipt(price: 700.00m);
        var identified = Receipt(price: 900.00m);
        identified.CustomerDocumentType = IdentityDocumentType.Dni;
        identified.CustomerDocumentNumber = "12345678";
        identified.CustomerName = "JUAN PÉREZ";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(anonymous), Is.EqualTo(["customer.documentType"]));
            Assert.That(Fields(inLimit), Is.Empty);
            Assert.That(Fields(identified), Is.Empty);
            // El monto es un parámetro: la norma puede cambiarlo.
            Assert.That(DocumentValidator.Validate(anonymous, ValidCompany(), new ValidationRules(ReceiptAmountRequiresCustomer: 1000m)), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Valid_each_item()
    {
        var document = Invoice(Line(1, 118.00m), Line(1, 10.00m, sunatCode: "10100000"));
        var first = document.Items.First();
        first.Description = " ";
        first.UnitOfMeasure = "unit";

        Assert.That(Fields(document), Is.EquivalentTo(["items[0].description", "items[0].unitOfMeasure", "items[1].sunatProductCode"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Detects_amounts_that_sunat_would_reject()
    {
        var calculatedBadIgv = Invoice();
        calculatedBadIgv.Items.First().Igv = 30.00m;
        var alteredTotal = Invoice();
        alteredTotal.Total = 200.00m;
        var allowedNotRate = Invoice();
        allowedNotRate.IgvPercentage = 16m;
        var exemptWithIgv = Invoice(Line(1, 50.00m, IgvAffectationType.Exempt));
        exemptWithIgv.Items.First().Igv = 9.00m;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(calculatedBadIgv), Is.EqualTo(["items[0].igv"]));
            Assert.That(Fields(alteredTotal), Is.EqualTo(["total"]));
            Assert.That(Fields(allowedNotRate), Does.Contain("igvPercentage"));
            Assert.That(Fields(exemptWithIgv), Is.EqualTo(["items[0].igv"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_invoice_without_items_not_is_valid()
    {
        var document = Invoice();
        document.Items.Clear();

        Assert.That(Fields(document), Does.Contain("items"));
    }

    /// <summary>Las reglas de valor unitario identifican el caso gratuito y el caso ordinario.</summary>
    [Test]
    public void Value_unit_keeps_code_by_the_operation()
    {
        var ordinary = Invoice();
        ordinary.Items.First().UnitValue = 0;
        var free = Invoice();
        free.Items.First().IgvAffectationType = IgvAffectationType.FreeExempt;
        free.Items.First().UnitValue = 1;

        var ordinaryError = DocumentValidator.Validate(ordinary, ValidCompany()).First(error => error.Field.EndsWith(".unitValue", StringComparison.Ordinal));
        var freeError = DocumentValidator.Validate(free, ValidCompany()).First(error => error.Field.EndsWith(".unitValue", StringComparison.Ordinal));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ordinaryError.MessageCode, Is.EqualTo("DomainTemplates.PositiveItemValue"));
            Assert.That(freeError.MessageCode, Is.EqualTo("DomainTemplates.FreeItemValue"));
        }
    }
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_invoice_to_credit_requires_installments_consistent()
    {
        // <summary>
        // Crea un comprobante de prueba al crédito con las cuotas indicadas.
        // </summary>
        // <param name="installments">Número, importe y día de vencimiento de cada cuota.</param>
        // <returns>El comprobante configurado para pago al crédito.</returns>
        static Document AtCredit(params (int Number, decimal Amount, int Day)[] installments)
        {
            var document = Invoice(Line(1, 300.00m));
            document.PaymentTerms = PaymentTerms.Credit;
            document.Installments = [.. installments.Select(q => new DocumentInstallment { Number = q.Number, Amount = q.Amount, DueDate = new DateOnly(2027, 2, q.Day) })];

            return document;
        }

        var atCashWithInstallments = AtCredit((1, 300.00m, 15));
        atCashWithInstallments.PaymentTerms = PaymentTerms.Cash;
        var withWithholding = AtCredit((1, 290.00m, 15));
        withWithholding.WithholdingAmount = 20m;
        var expired = AtCredit((1, 300.00m, 15));
        expired.Installments.First().DueDate = new DateOnly(2027, 1, 15);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(AtCredit((1, 150.00m, 15), (2, 150.00m, 28))), Is.Empty);
            Assert.That(Fields(AtCredit()), Is.EqualTo(["installments"]), "Sin cuotas");
            Assert.That(Fields(AtCredit((1, 200.00m, 15), (2, 200.00m, 28))), Is.EqualTo(["installments"]), "Supera el total");
            Assert.That(DocumentValidator.Validate(AtCredit((1, 200.00m, 15), (2, 200.00m, 28)), ValidCompany()).Single().MessageCode, Is.EqualTo("DomainTemplates.InstallmentsAboveTotal"));
            Assert.That(DocumentValidator.Validate(withWithholding, ValidCompany()).Any(error => error.MessageCode == "DomainTemplates.InstallmentsAboveNet"), Is.True);
            Assert.That(Fields(AtCredit((1, 100.00m, 15), (3, 100.00m, 28))), Is.EqualTo(["installments"]), "Numeración con saltos");
            Assert.That(Fields(AtCredit((1, 0m, 15))), Is.EqualTo(["installments"]), "Monto en cero");
            Assert.That(Fields(expired), Is.EqualTo(["installments"]), "Vence el mismo día de la emisión");
            Assert.That(Fields(atCashWithInstallments), Is.EqualTo(["installments"]), "Al contado con cuotas");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_note_requires_reference_reason_and_support()
    {
        var creditNote = Invoice();
        creditNote.DocumentType = DocumentType.CreditNote;

        Assert.That(Fields(creditNote), Is.EqualTo(["modifiedDocument", "reason.code", "reason.support"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_note_nontaxable_with_reason_13_is_valid_and_with_other_type_not()
    {
        var valid = Invoice(Line(1, 100m, IgvAffectationType.Nontaxable));
        valid.DocumentType = DocumentType.DebitNote;
        valid.Series = "F001";
        valid.ModifiedDocumentId = 1;
        valid.ModifiedDocumentType = DocumentType.Invoice;
        valid.ModifiedDocumentSeries = "F001";
        valid.ModifiedDocumentNumber = 1;
        valid.ReasonCode = DebitNoteReason.Penalties;
        valid.DescriptionReason = "Penalidad contractual";

        var invalid = Invoice();
        invalid.DocumentType = DocumentType.DebitNote;
        invalid.Series = "F001";
        invalid.ModifiedDocumentId = 1;
        invalid.ModifiedDocumentType = DocumentType.Invoice;
        invalid.ModifiedDocumentSeries = "F001";
        invalid.ModifiedDocumentNumber = 1;
        invalid.ReasonCode = DebitNoteReason.Penalties;
        invalid.DescriptionReason = "Penalidad contractual";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(valid), Is.Empty);
            Assert.That(Fields(invalid), Is.EqualTo(["reason.code"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Valid_against_the_catalogs_the_type_of_operation_the_affectation_and_the_code_of_product()
    {
        var catalogs = new TestCatalogs();
        var correct = Invoice(Line(1, 118.00m, sunatCode: "10101502"));
        var withProblems = Invoice(Line(1, 118.00m, sunatCode: "12345678"), Line(1, 10.00m));
        withProblems.OperationType = "9999";

        var withoutErrors = await DocumentValidator.ValidateCatalogsAsync(correct, catalogs, catalogs);
        var errors = await DocumentValidator.ValidateCatalogsAsync(withProblems, catalogs, catalogs);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutErrors, Is.Empty);
            Assert.That(errors.Select(e => e.Field), Is.EquivalentTo(["operationType", "items[0].sunatProductCode"]));
        }
    }

    /// <summary>
    /// Catálogos en memoria con los datos oficiales, en lugar de las tablas maestras.
    /// </summary>
    private sealed class TestCatalogs : ISunatCatalogRepository, ISunatProductRepository
    {

        /// <summary>
        /// Obtiene la información solicitada.
        /// </summary>
        /// <param name="number">Valor de entrada 'number'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatCatalogData> GetAsync(string number, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(SeedData.Catalogs.FirstOrDefault(c => c.Number == number));
        }

        /// <summary>
        /// Busca la información que cumple los criterios indicados.
        /// </summary>
        /// <param name="number">Valor de entrada 'number'.</param>
        /// <param name="code">Valor de entrada 'code'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatCatalogDataItem> SearchAsync(string number, string code, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(SeedData.Item(number, code));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="number">Valor de entrada 'number'.</param>
        /// <param name="code">Valor de entrada 'code'.</param>
        /// <param name="date">Valor de entrada 'date'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<bool> IsValidAsync(string number, string code, DateOnly date, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(SeedData.IsValid(number, code, date));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public void Refresh()
        {
            // Los datos de prueba no cambian.
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="code">Valor de entrada 'code'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<bool> IsValidAsync(string code, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(SunatProductCodes.HasValidFormat(code)
                && (code is SunatProductCodes.WithoutClassify or SunatProductCodes.Others || SeedData.Products.ContainsKey(code)));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="code">Valor de entrada 'code'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<string> DescriptionAsync(string code, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(code is not null && SeedData.Products.TryGetValue(code, out var description) ? description : null);
        }

        /// <summary>
        /// Busca la información que cumple los criterios indicados.
        /// </summary>
        /// <param name="text">Texto que se utilizará en la operación.</param>
        /// <param name="max">Valor de entrada 'max'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<IReadOnlyList<KeyValuePair<string, string>>> SearchAsync(string text, int max = 20, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<KeyValuePair<string, string>> results =
            [
                .. SeedData.Products
                    .Where(p => p.Key.StartsWith(text, StringComparison.Ordinal) || p.Value.Contains(text, StringComparison.OrdinalIgnoreCase))
                    .Take(max),
            ];

            return Task.FromResult(results);
        }
    }
}