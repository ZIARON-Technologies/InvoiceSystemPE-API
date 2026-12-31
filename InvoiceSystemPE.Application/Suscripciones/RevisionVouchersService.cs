using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta la cola de revisión y audita las descargas de evidencia.</summary>
public sealed class RevisionVouchersService(IRepositorioVouchersTransferencia vouchers, IRepositorioUsuarios usuarios, IAlmacenamientoArchivos almacenamiento, IRegistroAuditoria auditoria, IRepositorioEntidadesFinancieras entidades, TimeProvider reloj) : IRevisionVouchersService
{
    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<VoucherResueltoDetalle>>> ListarResueltosAsync(Guid operadorId, Guid? cuentaId, bool? aprobado, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<VoucherResueltoDetalle>>.Invalid("filtros", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<VoucherResueltoDetalle>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var (registros, total) = await vouchers.ListarResueltosAsync(cuentaId, aprobado, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.vouchers.resueltos.listar", Entidad = nameof(VoucherTransferencia), EntidadId = cuentaId?.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = registros.Select(x => new VoucherResueltoDetalle(x.IdPublico, x.Cuenta.IdPublico, x.Cuenta.Nombre, x.Orden.IdPublico, x.Orden.NombrePlan, x.Orden.Ciclo, x.Orden.Importe, x.CreadoEl, x.Aprobado.Value, x.ResueltoEl, x.ResueltoPor, x.MotivoResolucion, MapearDestino(x.DestinoTransferencia))).ToList();

        return ApiResponse<Pagina<VoucherResueltoDetalle>>.Ok(new Pagina<VoucherResueltoDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaVouchersListarResueltos, AppResponseCodes.Messages.EndpointOperations.PlataformaVouchersListarResueltos);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ResolverAsync(Guid operadorId, Guid voucherId, SolicitudResolucionVoucher solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (solicitud is null || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<bool>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation119, AppResponseCodes.Messages.BusinessErrors.Validation119);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden044, AppResponseCodes.Messages.BusinessErrors.Forbidden044);
        }

        var voucher = await vouchers.ObtenerPendienteAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound036, AppResponseCodes.Messages.BusinessErrors.NotFound036);
        }

        if (voucher.EnviadoPor == operadorId)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden045, AppResponseCodes.Messages.BusinessErrors.Forbidden045);
        }

        string hashReferencia = null;
        int? entidadFinancieraId = null;
        if (solicitud.Aprobar)
        {
            var entidad = solicitud.EntidadBancaria?.Trim().ToUpperInvariant();
            var referencia = solicitud.ReferenciaBancaria?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(entidad) || entidad.Length > 50 || string.IsNullOrEmpty(referencia) || referencia.Length > 100 || solicitud.ImporteConfirmado is null or <= 0
                || entidad.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            {
                return ApiResponse<bool>.Invalid("referenciaBancaria", AppResponseMessages.BusinessErrors.Validation120, AppResponseCodes.Messages.BusinessErrors.Validation120);
            }

            var entidadRegistrada = await entidades.ObtenerPorCodigoAsync(entidad, cancellationToken);
            if (entidadRegistrada is null)
            {
                return ApiResponse<bool>.Invalid("entidadBancaria", AppResponseMessages.BusinessErrors.Validation121, AppResponseCodes.Messages.BusinessErrors.Validation121);
            }
            if (voucher.DestinoTransferencia?.EntidadFinancieraId != entidadRegistrada.Id)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict150, AppResponseCodes.Messages.BusinessErrors.Conflict150);
            }
            entidadFinancieraId = entidadRegistrada.Id;

            var contenido = await almacenamiento.LeerAsync(voucher.Ruta, cancellationToken);
            if (contenido is null || contenido.LongLength != voucher.Tamano || !string.Equals(Convert.ToHexString(SHA256.HashData(contenido)), voucher.HashSha256, StringComparison.Ordinal))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict151, AppResponseCodes.Messages.BusinessErrors.Conflict151);
            }

            hashReferencia = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{entidadRegistrada.IdPublico:N}:{referencia}")));
        }

        var resultado = await vouchers.ResolverAsync(voucherId, operadorId, solicitud.Aprobar, motivo, entidadFinancieraId, hashReferencia, solicitud.ImporteConfirmado, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return resultado switch
        {
            ResultadoResolucionVoucher.Resuelto => ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaVouchersResolver, AppResponseCodes.Messages.EndpointOperations.PlataformaVouchersResolver),
            ResultadoResolucionVoucher.NoEncontrado => ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound037, AppResponseCodes.Messages.BusinessErrors.NotFound037),
            _ => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict152, AppResponseCodes.Messages.BusinessErrors.Conflict152)
        };
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<VoucherRevision>>> ListarAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<VoucherRevision>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation100, AppResponseCodes.Messages.BusinessErrors.Validation100);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<VoucherRevision>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var (registros, total) = await vouchers.ListarPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.vouchers.listar", Entidad = nameof(VoucherTransferencia), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = registros.Select(x => new VoucherRevision(x.IdPublico, x.Cuenta.IdPublico, x.Cuenta.Nombre, x.Orden.IdPublico, x.Orden.NombrePlan, x.Orden.Ciclo, x.Orden.Importe, x.CreadoEl, MapearDestino(x.DestinoTransferencia))).ToList();

        return ApiResponse<Pagina<VoucherRevision>>.Ok(new Pagina<VoucherRevision>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaVouchersListar, AppResponseCodes.Messages.EndpointOperations.PlataformaVouchersListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ArchivoDescarga>> DescargarAsync(Guid operadorId, Guid voucherId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<ArchivoDescarga>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var voucher = await vouchers.ObtenerPendienteAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound036, AppResponseCodes.Messages.BusinessErrors.NotFound036);
        }

        var contenido = await almacenamiento.LeerAsync(voucher.Ruta, cancellationToken);
        if (contenido is null || contenido.LongLength != voucher.Tamano || !string.Equals(Convert.ToHexString(SHA256.HashData(contenido)), voucher.HashSha256, StringComparison.Ordinal))
        {
            return ApiResponse<ArchivoDescarga>.Conflict(AppResponseMessages.BusinessErrors.Conflict151, AppResponseCodes.Messages.BusinessErrors.Conflict151);
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = voucher.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.vouchers.descargar", Entidad = nameof(VoucherTransferencia), EntidadId = voucher.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);

        return ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga($"voucher-{voucher.IdPublico:N}.bin", "application/octet-stream", contenido));
    }

    private static DestinoTransferenciaDetalle MapearDestino(DestinoTransferencia destino)
    {
        return destino is null ? null : new DestinoTransferenciaDetalle(destino.IdPublico, destino.EntidadFinanciera?.Codigo, destino.Entidad, destino.Titular, destino.Moneda, destino.NumeroCuenta, destino.Cci, destino.Activo);
    }
}