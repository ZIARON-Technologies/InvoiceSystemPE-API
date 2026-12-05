using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta operativa de vouchers; la autorización de plataforma se exige en el punto de entrada.</summary>
public interface IRevisionVouchersService
{
    /// <summary>Lista revisiones resueltas y audita la consulta.</summary>
    Task<Resultado<Pagina<VoucherResueltoDetalle>>> ListarResueltosAsync(Guid operadorId, Guid? cuentaId, bool? aprobado, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista vouchers pendientes y registra quién accedió.</summary>
    Task<Resultado<Pagina<VoucherRevision>>> ListarAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Descarga un voucher pendiente verificando su huella y auditando el acceso.</summary>
    Task<Resultado<ArchivoDescarga>> DescargarAsync(Guid operadorId, Guid voucherId, CancellationToken cancellationToken = default);

    /// <summary>Resuelve un voucher y activa el primer plan pagado solo si se confirma la transferencia.</summary>
    Task<Resultado<bool>> ResolverAsync(Guid operadorId, Guid voucherId, SolicitudResolucionVoucher solicitud, CancellationToken cancellationToken = default);
}