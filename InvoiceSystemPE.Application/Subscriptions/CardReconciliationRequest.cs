namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Referencia de prueba localizada por el operador y motivo de la revisión.</summary>
public sealed record CardReconciliationRequest(string ProviderReference, string Reason)
{
    /// <summary>Evita revelar la referencia en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(CardReconciliationRequest);
    }
}