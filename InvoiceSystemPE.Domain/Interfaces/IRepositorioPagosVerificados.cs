using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro idempotente de pagos consultados en el proveedor.</summary>
public interface IRepositorioPagosVerificados
{
    /// <summary>Busca la verificación vinculada al intento.</summary>
    Task<PagoVerificado> ObtenerAsync(long intentoId, CancellationToken cancellationToken = default);

    /// <summary>Guarda la verificación o devuelve la ya registrada por otra solicitud.</summary>
    Task<PagoVerificado> RegistrarAsync(PagoVerificado pago, CancellationToken cancellationToken = default);
}