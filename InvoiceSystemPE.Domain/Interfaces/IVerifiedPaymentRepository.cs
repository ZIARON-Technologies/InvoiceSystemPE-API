using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro idempotente de pagos consultados en el proveedor.</summary>
public interface IVerifiedPaymentRepository
{
    /// <summary>Busca la verificación vinculada al intento.</summary>
    Task<VerifiedPayment> GetAsync(long attemptId, CancellationToken cancellationToken = default);

    /// <summary>Guarda la verificación o devuelve la ya registrada por otra solicitud.</summary>
    Task<VerifiedPayment> RegisterAsync(VerifiedPayment payment, CancellationToken cancellationToken = default);
}