namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>
/// Contrato confirmado de la respuesta de desafío 3DS de Culqi. Solo cuando las tres propiedades del contrato están
/// definidas y la opción está habilitada, una respuesta con ese código y ese indicador (y sin un objeto cargo) se trata
/// como «requiere autenticación, cargo no creado». En cualquier otro caso la respuesta es incierta.
/// </summary>
public sealed class OpcionesAutenticacion3DSCulqi
{
    /// <summary>Habilita la continuación 3DS (además de los cargos de prueba).</summary>
    public bool Habilitada { get; set; }

    /// <summary>Código HTTP con que Culqi indica el desafío (confirmado por Culqi; 0 = sin confirmar).</summary>
    public int CodigoHttpDesafio { get; set; }

    /// <summary>Propiedad de primer nivel del cuerpo que indica el desafío (confirmada por Culqi).</summary>
    public string CampoIndicador { get; set; }

    /// <summary>Valor exacto de esa propiedad en un desafío (confirmado por Culqi).</summary>
    public string ValorIndicador { get; set; }

    /// <summary>
    /// Indica si la opción está habilitada y el contrato completo.
    /// </summary>
    /// <returns>Verdadero si se puede reconocer un desafío.</returns>
    public bool Configurada()
    {
        return Habilitada && CodigoHttpDesafio is >= 200 and <= 299 && !string.IsNullOrWhiteSpace(CampoIndicador) && CampoIndicador.Length <= 100 && !string.IsNullOrWhiteSpace(ValorIndicador) && ValorIndicador.Length <= 100;
    }
}