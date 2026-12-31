using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Contenido y condiciones para registrar un voucher.</summary>
public sealed record CargaVoucher(Stream Contenido, long Longitud, Guid DestinoId, bool AceptaCondiciones, string CondicionesJson);

/// <summary>Recepción de vouchers privados sin aprobación automática.</summary>
public interface IVouchersTransferenciaService
{
    /// <summary>Valida y lee de forma limitada la carga antes de registrar el voucher.</summary>
    Task<ApiResponse<VoucherDetalle>> RegistrarCargaAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CargaVoucher carga, CancellationToken cancellationToken = default);

    /// <summary>Registra un voucher para una orden de la cuenta del propietario.</summary>
#pragma warning disable S107
    Task<ApiResponse<VoucherDetalle>> RegistrarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, Guid destinoId, bool aceptaCondiciones, CondicionesCheckout condiciones, byte[] contenido, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Consulta la constancia de recepción de la orden de la cuenta.</summary>
    Task<ApiResponse<VoucherDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);
}