using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro privado de vouchers de transferencia por cuenta.</summary>
public interface IRepositorioVouchersTransferencia
{
    /// <summary>Obtiene el identificador de un destino, incluso si ya no admite pagos nuevos.</summary>
    Task<int?> ObtenerDestinoAsync(Guid destinoId, CancellationToken cancellationToken = default);

    /// <summary>Registra un voucher privado si no hay otro pago pendiente en la cuenta.</summary>
    Task<VoucherTransferencia> RegistrarAsync(VoucherTransferencia voucher, byte[] contenido, CancellationToken cancellationToken = default);

    /// <summary>Busca el voucher de una orden dentro de su cuenta titular.</summary>
    Task<VoucherTransferencia> ObtenerAsync(int cuentaId, long ordenId, CancellationToken cancellationToken = default);

    /// <summary>Lista revisiones resueltas con filtros opcionales, sin cargar el archivo.</summary>
    Task<(IReadOnlyList<VoucherTransferencia> Items, int Total)> ListarResueltosAsync(Guid? cuentaId, bool? aprobado, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista vouchers pendientes para la revisión operativa de plataforma.</summary>
    Task<(IReadOnlyList<VoucherTransferencia> Items, int Total)> ListarPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un voucher pendiente por su identificador público para revisión.</summary>
    Task<VoucherTransferencia> ObtenerPendienteAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Resuelve una revisión y aplica la suscripción en la misma transacción cuando se aprueba.</summary>
#pragma warning disable S107
    Task<ResultadoResolucionVoucher> ResolverAsync(Guid idPublico, Guid operadorId, bool aprobar, string motivo, int? entidadFinancieraId, string hashReferencia, decimal? importeConfirmado, DateTime ahoraUtc, CancellationToken cancellationToken = default);
#pragma warning restore S107
}