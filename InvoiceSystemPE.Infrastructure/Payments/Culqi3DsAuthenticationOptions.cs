namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>
/// Contrato confirmado de la respuesta de desafío 3DS de Culqi. Solo cuando las tres propiedades del contrato están
/// definidas y la opción está habilitada, una respuesta con ese código y ese indicador (y sin un objeto cargo) se trata
/// como «requiere autenticación, cargo no creado». En cualquier otro caso la respuesta es incierta.
/// </summary>
public sealed class Culqi3DsAuthenticationOptions
{
    /// <summary>Habilita la continuación 3DS (además de los cargos de prueba).</summary>
    public bool Enabled { get; set; }

    /// <summary>Código HTTP con que Culqi indica el desafío (confirmado por Culqi; 0 = sin confirmar).</summary>
    public int ChallengeHttpCode { get; set; }

    /// <summary>Propiedad de primer nivel del cuerpo que indica el desafío (confirmada por Culqi).</summary>
    public string IndicatorField { get; set; }

    /// <summary>Valor exacto de esa propiedad en un desafío (confirmado por Culqi).</summary>
    public string IndicatorValue { get; set; }

    /// <summary>
    /// Indica si la opción está habilitada y el contrato completo.
    /// </summary>
    /// <returns>Verdadero si se puede reconocer un desafío.</returns>
    public bool Configured()
    {
        return Enabled && ChallengeHttpCode is >= 200 and <= 299 && !string.IsNullOrWhiteSpace(IndicatorField) && IndicatorField.Length <= 100 && !string.IsNullOrWhiteSpace(IndicatorValue) && IndicatorValue.Length <= 100;
    }
}