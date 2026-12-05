using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Recepción de vouchers privados sin aprobación automática.</summary>
public interface IVouchersTransferenciaService
{
    /// <summary>Registra un voucher para una orden de la cuenta del propietario.</summary>
#pragma warning disable S107
    Task<Resultado<VoucherDetalle>> RegistrarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, Guid destinoId, bool aceptaCondiciones, CondicionesCheckout condiciones, byte[] contenido, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Consulta la constancia de recepción de la orden de la cuenta.</summary>
    Task<Resultado<VoucherDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);
}