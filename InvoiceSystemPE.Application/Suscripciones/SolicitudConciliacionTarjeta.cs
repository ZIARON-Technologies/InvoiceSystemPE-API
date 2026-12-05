namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Referencia de prueba localizada por el operador y motivo de la revisión.</summary>
public sealed record SolicitudConciliacionTarjeta(string ReferenciaProveedor, string Motivo)
{
    /// <summary>Evita revelar la referencia en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(SolicitudConciliacionTarjeta);
    }
}