using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Valida y almacena evidencia de transferencia sin considerar el pago como confirmado.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class VouchersTransferenciaService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioIntentosPago intentos, IRepositorioVouchersTransferencia vouchers, IRepositorioCupones cupones, ICotizacionPlanesService cotizaciones, IOrdenesContratacionService ordenes, IAnalizadorArchivos analizador, OpcionesTransferencia opciones, OpcionesCheckout opcionesCheckout, TimeProvider reloj) : IVouchersTransferenciaService
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<VoucherDetalle>> RegistrarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, Guid destinoId, bool aceptaCondiciones, CondicionesCheckout condiciones, byte[] contenido, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!opciones.Habilitado || opciones.MaxBytesVoucher <= 0)
        {
            return Resultado<VoucherDetalle>.Conflicto("La recepción de transferencias aún no está disponible.");
        }

        if (destinoId == Guid.Empty)
        {
            return Resultado<VoucherDetalle>.Invalido("destinoId", "Selecciona la cuenta de destino de la transferencia.");
        }

        if (contenido is null || contenido.Length == 0 || contenido.Length > opciones.MaxBytesVoucher)
        {
            return Resultado<VoucherDetalle>.Invalido("archivo", "Adjunta una imagen dentro del tamaño permitido.");
        }

        var tipo = TipoImagen(contenido);
        if (tipo is null)
        {
            return Resultado<VoucherDetalle>.Invalido("archivo", "Adjunta un archivo con formato PNG o JPEG.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<VoucherDetalle>.Prohibido("Solo el propietario puede registrar un voucher de esta cuenta.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return Resultado<VoucherDetalle>.NoEncontrado("No encontramos la orden de contratación.");
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return Resultado<VoucherDetalle>.Conflicto("La propuesta personalizada ya no está vigente o sus condiciones cambiaron.");
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        if (!aceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return Resultado<VoucherDetalle>.Conflicto("Revisa y confirma las condiciones de la orden antes de continuar.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(contenido));
        var existente = await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.HashSha256 == hash && existente.DestinoTransferencia?.IdPublico == destinoId)
            {
                return Resultado<VoucherDetalle>.Ok(Mapear(existente));
            }

            var mensaje = existente.Aprobado == false && !existente.PendienteRevision
                ? "El voucher fue rechazado. Para enviar otra evidencia, crea una nueva orden y revisa las condiciones."
                : "Esta orden ya tiene un voucher. Consulta su estado.";
            return Resultado<VoucherDetalle>.Conflicto(mensaje);
        }

        var destino = await vouchers.ObtenerDestinoAsync(destinoId, cancellationToken);
        if (destino is null)
        {
            return Resultado<VoucherDetalle>.Conflicto("No encontramos el destino indicado. Si ya transferiste, contacta a soporte para revisar el pago.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, opcionesCheckout.MinutosVigencia);
        if (opcionesCheckout.MinutosVigencia <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return Resultado<VoucherDetalle>.Conflicto("La orden venció. Consulta el plan nuevamente.");
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return Resultado<VoucherDetalle>.Conflicto("La reserva del cupón ya no está disponible.");
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return Resultado<VoucherDetalle>.Conflicto("Acepta primero las condiciones completas del cambio de plan.");
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, condiciones.Ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Exito)
            {
                return Resultado<VoucherDetalle>.Conflicto(vigente.Mensaje);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, condiciones.Ciclo), cancellationToken);
            if (!cotizacion.Exito || cotizacion.Valor.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return Resultado<VoucherDetalle>.Conflicto("El plan o su precio cambió. Consulta nuevamente antes de continuar.");
            }
        }

        var analisis = await analizador.AnalizarAsync(contenido, cancellationToken);
        if (analisis == ResultadoAnalisisArchivo.AmenazaDetectada)
        {
            return Resultado<VoucherDetalle>.Invalido("archivo", "El archivo no superó el análisis de seguridad.");
        }

        if (analisis != ResultadoAnalisisArchivo.SinDetecciones)
        {
            return Resultado<VoucherDetalle>.Conflicto("No se pudo verificar la seguridad del archivo. Inténtalo más tarde.");
        }

        var id = Guid.NewGuid();
        var voucher = new VoucherTransferencia { IdPublico = id, CuentaId = cuenta.Value, OrdenContratacionId = orden.Id, DestinoTransferenciaId = destino.Value, Ruta = $"transferencias/{id:N}", HashSha256 = hash, TipoContenido = tipo, Tamano = contenido.Length, EnviadoPor = usuarioIdPublico };
        var registrado = await vouchers.RegistrarAsync(voucher, contenido, cancellationToken);

        if (registrado is null)
        {
            return Resultado<VoucherDetalle>.Conflicto("Existe otro pago pendiente o la cuenta ya no admite esta orden.");
        }

        var guardado = await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);
        return Resultado<VoucherDetalle>.Ok(Mapear(guardado ?? registrado, destinoId));
    }

    /// <inheritdoc />
    public async Task<Resultado<VoucherDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<VoucherDetalle>.Prohibido("Solo el propietario puede consultar el voucher de esta cuenta.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var voucher = orden is null ? null : await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);

        return voucher is null ? Resultado<VoucherDetalle>.NoEncontrado("No encontramos un voucher para esta orden.") : Resultado<VoucherDetalle>.Ok(Mapear(voucher));
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    private static VoucherDetalle Mapear(VoucherTransferencia voucher, Guid? destinoId = null)
    {
        return new VoucherDetalle(voucher.IdPublico, voucher.PendienteRevision, voucher.CreadoEl, voucher.Aprobado, voucher.ResueltoEl, voucher.MotivoResolucion, voucher.DestinoTransferencia?.IdPublico ?? destinoId, voucher.DestinoTransferencia?.Activo);
    }

    private static string TipoImagen(byte[] contenido)
    {
        ReadOnlySpan<byte> png = [137, 80, 78, 71, 13, 10, 26, 10];
        ReadOnlySpan<byte> jpeg = [255, 216, 255];
        if (contenido.AsSpan().StartsWith(png))
        {
            return "image/png";
        }

        return contenido.AsSpan().StartsWith(jpeg) ? "image/jpeg" : null;
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó.
    /// </summary>
    /// <param name="orden">Orden de contratación.</param>
    /// <param name="reservaCupon">Reserva del cupón aplicado (puede ser null).</param>
    /// <param name="minutosVigencia">Minutos de vigencia de una orden nueva.</param>
    /// <returns>La fecha UTC de vencimiento, o null si no tiene.</returns>
    private static DateTime? VencimientoOrden(OrdenContratacion orden, RedencionCupon reservaCupon, int minutosVigencia)
    {
        if (reservaCupon is not null)
        {
            return reservaCupon.ReservaVenceEl;
        }

        if (orden.PeriodoOrigenId is null)
        {
            var vencimiento = orden.CreadoEl.AddMinutes(minutosVigencia);
            return orden.PropuestaPersonalizada is { } propuesta && propuesta.VenceEl < vencimiento ? propuesta.VenceEl : vencimiento;
        }

        return orden.CotizacionVenceEl;
    }
}