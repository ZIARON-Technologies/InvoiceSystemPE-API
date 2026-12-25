using InvoiceSystemPE.Common;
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
    private static readonly System.Text.Json.JsonSerializerOptions OpcionesJson = new(System.Text.Json.JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<ApiResponse<VoucherDetalle>> RegistrarCargaAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CargaVoucher carga, CancellationToken cancellationToken = default)
    {
        if (!opciones.Habilitado || opciones.MaxBytesVoucher <= 0)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.HttpErrors.Message003, AppResponseCodes.Messages.HttpErrors.Message003);
        }

        if (carga?.Contenido is null || carga.Longitud <= 0 || carga.Longitud > opciones.MaxBytesVoucher || carga.CondicionesJson is null || carga.CondicionesJson.Length > 8192)
        {
            return new ApiResponse<VoucherDetalle>(false, null, AppResponseMessages.HttpErrors.Message004, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message004);
        }

        if (carga.DestinoId == Guid.Empty)
        {
            return ApiResponse<VoucherDetalle>.Invalid("destinoId", AppResponseMessages.ControllerValidation.Message002, AppResponseCodes.Messages.ControllerValidation.Message002);
        }

        CondicionesCheckout condiciones;
        try
        {
            condiciones = System.Text.Json.JsonSerializer.Deserialize<CondicionesCheckout>(carga.CondicionesJson, OpcionesJson);
        }
        catch (System.Text.Json.JsonException)
        {
            return new ApiResponse<VoucherDetalle>(false, null, AppResponseMessages.HttpErrors.Message005, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message005);
        }

        await using var memoria = new MemoryStream();
        var buffer = new byte[81920];
        int leidos;
        while ((leidos = await carga.Contenido.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoria.Length + leidos > opciones.MaxBytesVoucher)
            {
                return new ApiResponse<VoucherDetalle>(false, null, AppResponseMessages.HttpErrors.Message006, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message006);
            }

            await memoria.WriteAsync(buffer.AsMemory(0, leidos), cancellationToken);
        }

        return await RegistrarAsync(empresaId, usuarioIdPublico, ordenId, carga.DestinoId, carga.AceptaCondiciones, condiciones, memoria.ToArray(), cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<VoucherDetalle>> RegistrarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, Guid destinoId, bool aceptaCondiciones, CondicionesCheckout condiciones, byte[] contenido, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!opciones.Habilitado || opciones.MaxBytesVoucher <= 0)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict173, AppResponseCodes.Messages.BusinessErrors.Conflict173);
        }

        if (destinoId == Guid.Empty)
        {
            return ApiResponse<VoucherDetalle>.Invalid("destinoId", AppResponseMessages.BusinessErrors.Validation129, AppResponseCodes.Messages.BusinessErrors.Validation129);
        }

        if (contenido is null || contenido.Length == 0 || contenido.Length > opciones.MaxBytesVoucher)
        {
            return ApiResponse<VoucherDetalle>.Invalid("archivo", AppResponseMessages.BusinessErrors.Validation130, AppResponseCodes.Messages.BusinessErrors.Validation130);
        }

        var tipo = TipoImagen(contenido);
        if (tipo is null)
        {
            return ApiResponse<VoucherDetalle>.Invalid("archivo", AppResponseMessages.BusinessErrors.Validation131, AppResponseCodes.Messages.BusinessErrors.Validation131);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<VoucherDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden058, AppResponseCodes.Messages.BusinessErrors.Forbidden058);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return ApiResponse<VoucherDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        if (!aceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict174, AppResponseCodes.Messages.BusinessErrors.Conflict174);
        }

        var hash = Convert.ToHexString(SHA256.HashData(contenido));
        var existente = await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.HashSha256 == hash && existente.DestinoTransferencia?.IdPublico == destinoId)
            {
                return ApiResponse<VoucherDetalle>.Ok(Mapear(existente), AppResponseMessages.EndpointOperations.SuscripcionRegistrarVoucher, AppResponseCodes.Messages.EndpointOperations.SuscripcionRegistrarVoucher);
            }

            var mensaje = existente.Aprobado == false && !existente.PendienteRevision
                ? AppResponseMessages.CompanyAndVoucher.VoucherRejected
                : AppResponseMessages.CompanyAndVoucher.VoucherAlreadyExists;
            return ApiResponse<VoucherDetalle>.Conflict(mensaje, existente.Aprobado == false && !existente.PendienteRevision
                ? AppResponseCodes.Messages.CompanyAndVoucher.VoucherRejected
                : AppResponseCodes.Messages.CompanyAndVoucher.VoucherAlreadyExists);
        }

        var destino = await vouchers.ObtenerDestinoAsync(destinoId, cancellationToken);
        if (destino is null)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict175, AppResponseCodes.Messages.BusinessErrors.Conflict175);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, opcionesCheckout.MinutosVigencia);
        if (opcionesCheckout.MinutosVigencia <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, condiciones.Ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, orden.PropuestaPersonalizadaId is not null);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Status)
            {
                return ApiResponse<VoucherDetalle>.Conflict(vigente.Message, vigente.MessageCode);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, condiciones.Ciclo), cancellationToken);
            if (!cotizacion.Status || cotizacion.Value.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict053, AppResponseCodes.Messages.BusinessErrors.Conflict053);
            }
        }

        var analisis = await analizador.AnalizarAsync(contenido, cancellationToken);
        if (analisis == ResultadoAnalisisArchivo.AmenazaDetectada)
        {
            return ApiResponse<VoucherDetalle>.Invalid("archivo", AppResponseMessages.BusinessErrors.Validation132, AppResponseCodes.Messages.BusinessErrors.Validation132);
        }

        if (analisis != ResultadoAnalisisArchivo.SinDetecciones)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict176, AppResponseCodes.Messages.BusinessErrors.Conflict176);
        }

        var id = Guid.NewGuid();
        var voucher = new VoucherTransferencia { IdPublico = id, CuentaId = cuenta.Value, OrdenContratacionId = orden.Id, DestinoTransferenciaId = destino.Value, Ruta = $"transferencias/{id:N}", HashSha256 = hash, TipoContenido = tipo, Tamano = contenido.Length, EnviadoPor = usuarioIdPublico };
        var registrado = await vouchers.RegistrarAsync(voucher, contenido, cancellationToken);

        if (registrado is null)
        {
            return ApiResponse<VoucherDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict177, AppResponseCodes.Messages.BusinessErrors.Conflict177);
        }

        var guardado = await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);
        return ApiResponse<VoucherDetalle>.Ok(Mapear(guardado ?? registrado, destinoId), AppResponseMessages.EndpointOperations.SuscripcionRegistrarVoucher, AppResponseCodes.Messages.EndpointOperations.SuscripcionRegistrarVoucher);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<VoucherDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<VoucherDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden059, AppResponseCodes.Messages.BusinessErrors.Forbidden059);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var voucher = orden is null ? null : await vouchers.ObtenerAsync(cuenta.Value, orden.Id, cancellationToken);

        return voucher is null ? ApiResponse<VoucherDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound040, AppResponseCodes.Messages.BusinessErrors.NotFound040) : ApiResponse<VoucherDetalle>.Ok(Mapear(voucher), AppResponseMessages.EndpointOperations.SuscripcionObtenerVoucher, AppResponseCodes.Messages.EndpointOperations.SuscripcionObtenerVoucher);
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