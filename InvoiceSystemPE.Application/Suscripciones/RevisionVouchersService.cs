using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta la cola de revisión y audita las descargas de evidencia.</summary>
public sealed class RevisionVouchersService(IRepositorioVouchersTransferencia vouchers, IRepositorioUsuarios usuarios, IAlmacenamientoArchivos almacenamiento, IRegistroAuditoria auditoria, IRepositorioEntidadesFinancieras entidades, TimeProvider reloj) : IRevisionVouchersService
{
    /// <inheritdoc />
    public async Task<Resultado<Pagina<VoucherResueltoDetalle>>> ListarResueltosAsync(Guid operadorId, Guid? cuentaId, bool? aprobado, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<VoucherResueltoDetalle>>.Invalido("filtros", "Revisa la cuenta y la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<VoucherResueltoDetalle>>.Prohibido("El operador no está disponible.");
        }

        var (registros, total) = await vouchers.ListarResueltosAsync(cuentaId, aprobado, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.vouchers.resueltos.listar", Entidad = nameof(VoucherTransferencia), EntidadId = cuentaId?.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = registros.Select(x => new VoucherResueltoDetalle(x.IdPublico, x.Cuenta.IdPublico, x.Cuenta.Nombre, x.Orden.IdPublico, x.Orden.NombrePlan, x.Orden.Ciclo, x.Orden.Importe, x.CreadoEl, x.Aprobado.Value, x.ResueltoEl, x.ResueltoPor, x.MotivoResolucion, MapearDestino(x.DestinoTransferencia))).ToList();

        return Resultado<Pagina<VoucherResueltoDetalle>>.Ok(new Pagina<VoucherResueltoDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<bool>> ResolverAsync(Guid operadorId, Guid voucherId, SolicitudResolucionVoucher solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (solicitud is null || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return Resultado<bool>.Invalido("motivo", "Indica el motivo de la decisión, hasta 500 caracteres.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible para resolver la transferencia.");
        }

        var voucher = await vouchers.ObtenerPendienteAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return Resultado<bool>.NoEncontrado("No encontramos un voucher pendiente con ese identificador.");
        }

        if (voucher.EnviadoPor == operadorId)
        {
            return Resultado<bool>.Prohibido("Otro operador debe revisar esta transferencia.");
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
                return Resultado<bool>.Invalido("referenciaBancaria", "Indica la entidad, la referencia bancaria y el importe comprobado.");
            }

            var entidadRegistrada = await entidades.ObtenerPorCodigoAsync(entidad, cancellationToken);
            if (entidadRegistrada is null)
            {
                return Resultado<bool>.Invalido("entidadBancaria", "Selecciona una entidad financiera registrada en el catálogo.");
            }
            if (voucher.DestinoTransferencia?.EntidadFinancieraId != entidadRegistrada.Id)
            {
                return Resultado<bool>.Conflicto("La entidad indicada no corresponde al destino seleccionado para esta transferencia.");
            }
            entidadFinancieraId = entidadRegistrada.Id;

            var contenido = await almacenamiento.LeerAsync(voucher.Ruta, cancellationToken);
            if (contenido is null || contenido.LongLength != voucher.Tamano || !string.Equals(Convert.ToHexString(SHA256.HashData(contenido)), voucher.HashSha256, StringComparison.Ordinal))
            {
                return Resultado<bool>.Conflicto("La evidencia no está disponible o no coincide con su huella registrada.");
            }

            hashReferencia = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{entidadRegistrada.IdPublico:N}:{referencia}")));
        }

        var resultado = await vouchers.ResolverAsync(voucherId, operadorId, solicitud.Aprobar, motivo, entidadFinancieraId, hashReferencia, solicitud.ImporteConfirmado, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return resultado switch
        {
            ResultadoResolucionVoucher.Resuelto => Resultado<bool>.Ok(true),
            ResultadoResolucionVoucher.NoEncontrado => Resultado<bool>.NoEncontrado("No encontramos el voucher."),
            _ => Resultado<bool>.Conflicto("No se pudo resolver: verifica el importe, la referencia y el estado de la cuenta.")
        };
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<VoucherRevision>>> ListarAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<VoucherRevision>>.Invalido("paginacion", "Indica una página válida y un tamaño entre 1 y 100.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<VoucherRevision>>.Prohibido("El operador no está disponible.");
        }

        var (registros, total) = await vouchers.ListarPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.vouchers.listar", Entidad = nameof(VoucherTransferencia), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var items = registros.Select(x => new VoucherRevision(x.IdPublico, x.Cuenta.IdPublico, x.Cuenta.Nombre, x.Orden.IdPublico, x.Orden.NombrePlan, x.Orden.Ciclo, x.Orden.Importe, x.CreadoEl, MapearDestino(x.DestinoTransferencia))).ToList();

        return Resultado<Pagina<VoucherRevision>>.Ok(new Pagina<VoucherRevision>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<ArchivoDescarga>> DescargarAsync(Guid operadorId, Guid voucherId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<ArchivoDescarga>.Prohibido("El operador no está disponible.");
        }

        var voucher = await vouchers.ObtenerPendienteAsync(voucherId, cancellationToken);
        if (voucher is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado("No encontramos un voucher pendiente con ese identificador.");
        }

        var contenido = await almacenamiento.LeerAsync(voucher.Ruta, cancellationToken);
        if (contenido is null || contenido.LongLength != voucher.Tamano || !string.Equals(Convert.ToHexString(SHA256.HashData(contenido)), voucher.HashSha256, StringComparison.Ordinal))
        {
            return Resultado<ArchivoDescarga>.Conflicto("La evidencia no está disponible o no coincide con su huella registrada.");
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = voucher.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.vouchers.descargar", Entidad = nameof(VoucherTransferencia), EntidadId = voucher.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);

        return Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga($"voucher-{voucher.IdPublico:N}.bin", "application/octet-stream", contenido));
    }

    private static DestinoTransferenciaDetalle MapearDestino(DestinoTransferencia destino)
    {
        return destino is null ? null : new DestinoTransferenciaDetalle(destino.IdPublico, destino.EntidadFinanciera?.Codigo, destino.Entidad, destino.Titular, destino.Moneda, destino.NumeroCuenta, destino.Cci, destino.Activo);
    }
}