namespace InvoiceSystemPE.Domain.Models;

/// <summary>Información mínima para un único envío de renovación de prueba.</summary>
public sealed record ReservedRenewalSubmission(long AttemptId, Guid OrderId, int AccountId, Guid CardId, string ProtectedCard, decimal Amount, string Email)
{
    /// <summary>No revela la referencia cifrada ni el correo en diagnósticos.</summary>
    public override string ToString()
    {
        return nameof(ReservedRenewalSubmission);
    }
}