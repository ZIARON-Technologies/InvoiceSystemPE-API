using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Client;

/// <summary>
/// Respuesta cruda del servicio web: el resultado, una falla SOAP o un error de comunicación.
/// </summary>
/// <param name="Result">Elemento de respuesta de la operación (por ejemplo <c>sendBillResponse</c>), si la hubo.</param>
/// <param name="FailureCode">Código de SUNAT extraído de la falla SOAP (por ejemplo "0102"), si lo hubo.</param>
/// <param name="FailureMessage">Texto de la falla SOAP (<c>faultstring</c> y detalle).</param>
/// <param name="CommunicationError">Descripción del error de red o del tiempo agotado; <c>null</c> si SUNAT respondió.</param>
public sealed record SoapResponse(XElement Result, string FailureCode, string FailureMessage, string CommunicationError)
{
    /// <summary>
    /// Si SUNAT respondió con una falla SOAP.
    /// </summary>
    public bool IsFailure
    {
        get
        {
            return CommunicationError is null && (FailureCode is not null || FailureMessage is not null);
        }
    }

    /// <summary>
    /// Texto del primer elemento con ese nombre dentro del resultado (sin importar el espacio de nombres).
    /// </summary>
    /// <param name="element">Valor de entrada 'element'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Value(string element)
    {
        return Result?.DescendantsAndSelf().FirstOrDefault(e => e.Name.LocalName == element)?.Value;
    }
}