using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Errors;
using InvoiceSystemPE.Sunat.Packaging;
using System.Text;
using System.Xml.Linq;
using InvoiceSystemPE.UnitTests.Seed;

namespace InvoiceSystemPE.UnitTests.Submission;

/// <summary>
/// ZIP, sobre SOAP, CDR y códigos de retorno: cómo se arma lo que se envía y cómo se lee lo que vuelve.
/// </summary>
[TestFixture]
public class SunatResponseTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_zip_carries_a_only_xml_with_the_name_indicated()
    {
        var content = Encoding.UTF8.GetBytes("<Invoice/>");

        var zip = ZipFile.Compress("20123456789-01-F001-1.xml", content);
        var extracted = ZipFile.ExtractXml(zip);

        Assert.That(extracted, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(extracted.Value.Name, Is.EqualTo("20123456789-01-F001-1.xml"));
            Assert.That(extracted.Value.Content, Is.EqualTo(content));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_over_soap_carries_the_user_sol_and_the_parameters_without_space_of_names()
    {
        var over = SunatSoapClient.BuildOver("20123456789MODDATOS", "MODDATOS", "sendBill",
            [new XElement("fileName", "a.zip"), new XElement("contentFile", "QUJD")]);

        XNamespace wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
        XNamespace be = "http://service.sunat.gob.pe";
        var operation = over.Descendants(be + "sendBill").Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(over.Descendants(wsse + "Username").Single().Value, Is.EqualTo("20123456789MODDATOS"));
            Assert.That(over.Descendants(wsse + "Password").Single().Value, Is.EqualTo("MODDATOS"));
            Assert.That(operation.Element("fileName")?.Value, Is.EqualTo("a.zip"));
            Assert.That(operation.Element("contentFile")?.Value, Is.EqualTo("QUJD"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="faultcode">Valor de entrada 'faultcode'.</param>
    /// <param name="faultstring">Valor de entrada 'faultstring'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("soap-env:Client.0102", "Usuario o contrasena incorrectos", "0102")]
    [TestCase("soap-env:Client.2800", "El dato ingresado en el tipo de documento...", "2800")]
    [TestCase("soap-env:Server", "0100 - El sistema no puede responder su solicitud", "0100")]
    [TestCase("env:Client", "Error sin código", null)]
    public void Reads_the_code_of_one_failure_soap(string faultcode, string faultstring, string expected)
    {
        var response = SunatSoapClient.ReadResponse(TestData.Failure(faultcode, faultstring), "sendBill");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.IsFailure, Is.True);
            Assert.That(response.FailureCode, Is.EqualTo(expected));
            Assert.That(response.FailureMessage, Is.EqualTo(faultstring));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Reads_the_response_correct_of_send_bill()
    {
        var response = SunatSoapClient.ReadResponse(TestData.BillSendResponse("UEsDBA=="), "sendBill");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.IsFailure, Is.False);
            Assert.That(response.CommunicationError, Is.Null);
            Assert.That(response.Value("applicationResponse"), Is.EqualTo("UEsDBA=="));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_response_that_not_is_xml_is_a_error_of_communication()
    {
        var response = SunatSoapClient.ReadResponse("<html>Servicio no disponible", "sendBill");

        Assert.That(response.CommunicationError, Does.Contain("no es XML"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Reads_the_cdr_accepted_with_observations()
    {
        var cdr = TestData.Cdr(0, "La Factura numero F001-1, ha sido aceptada", "4287 - El precio unitario de la operación que está informando difiere...", "4252 - El dato ingresado como atributo @listName es incorrecto.");

        var read = CdrReader.Read(Encoding.UTF8.GetBytes(cdr));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(read.ResponseCode, Is.Zero);
            Assert.That(read.Description, Does.Contain("ha sido aceptada"));
            Assert.That(read.Reference, Is.EqualTo("F001-1"));
            Assert.That(read.Observations.Select(o => o.Code), Is.EqualTo(["4287", "4252"]));
            Assert.That(read.Observations[0].Message, Does.StartWith("El precio unitario"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void A_xml_that_not_is_cdr_not_takes_as_accepted()
    {
        Assert.That(() => CdrReader.Read(Encoding.UTF8.GetBytes("<Otro/>")), Throws.TypeOf<FormatException>());
    }

    /// <summary>
    /// La semilla de la tabla <c>Catalog.SunatResponseCode</c> trae la lista completa de códigos de retorno.
    /// </summary>
    [Test]
    public void Seed_has_the_complete_list_of_response_codes()
    {
        var codes = SeedData.ResponseCodes;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codes, Has.Count.GreaterThan(2000));
            Assert.That(codes["0100"], Does.StartWith("El sistema no puede responder"));
            Assert.That(codes["2800"], Does.Contain("tipo de documento de identidad"));
            Assert.That(codes.Keys.All(code => code.Length == 4 && code.All(char.IsAsciiDigit)), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("0100", SubmissionResult.TemporaryError)]
    [TestCase("0109", SubmissionResult.TemporaryError)]
    [TestCase("0140", SubmissionResult.TemporaryError)]
    [TestCase("0102", SubmissionResult.NotReceived)]
    [TestCase("0151", SubmissionResult.NotReceived)]
    [TestCase("1033", SubmissionResult.NotReceived)]
    [TestCase("1032", SubmissionResult.Rejected)]
    [TestCase("2800", SubmissionResult.Rejected)]
    [TestCase("3244", SubmissionResult.Rejected)]
    [TestCase("4287", SubmissionResult.AcceptedWithObservations)]
    [TestCase(null, SubmissionResult.TemporaryError)]
    public void Classifies_the_codes_by_range(string code, SubmissionResult expected)
    {
        Assert.That(SunatResponseCodes.Classify(code), Is.EqualTo(expected));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_messages_say_that_do()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatResponseCodes.MessageForUser("0102", "Descripción oficial", null), Does.Contain("clave SOL"));
            Assert.That(SunatResponseCodes.MessageForUser("3244", "debe consignar la informacion del tipo de transaccion del comprobante", null), Is.EqualTo("SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244)."));
            Assert.That(SunatResponseCodes.MessageForUser("9998", null, "texto de la respuesta"), Is.EqualTo("SUNAT: Texto de la respuesta (código 9998)."));
            Assert.That(SunatResponseCodes.MessageForUser(null, null, "algo pasó"), Is.EqualTo("Algo pasó"));
        }
    }
}