using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta una referencia de prueba al proveedor antes de intentar aplicarla.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class ConciliacionAdministrativaService(IRepositorioUsuarios usuarios, IRepositorioIntentosPago intentos, IRegistroAuditoria auditoria, IPasarelaOrdenes ordenes, IPasarelaCargos pasarelaCargos, ICheckoutService checkout, ICargosTokenizadosService cargos, TimeProvider reloj, OpcionesConciliacionPagos opcionesConciliacion = null) : IConciliacionAdministrativaService
{
    /// <summary>Conciliación administrativa auditada sin reenviar ni crear cargos.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> ConciliarAsync(Guid operadorId, Guid ordenId, SolicitudConciliacionAdministrativa solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500 || string.IsNullOrWhiteSpace(referencia) || referencia.Length > 100
            || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || !(referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.StartsWith("chr_test_", StringComparison.Ordinal)))
        {
            return ApiResponse<bool>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation079, AppResponseCodes.Messages.BusinessErrors.Validation079);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio == MedioIntentoPago.Orden && !referencia.StartsWith("ord_test_", StringComparison.Ordinal)
            || (intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) && !referencia.StartsWith("chr_test_", StringComparison.Ordinal))
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound023, AppResponseCodes.Messages.BusinessErrors.NotFound023);
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = intento.Orden.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.pagos.conciliar", Entidad = nameof(IntentoPago), EntidadId = intento.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { Motivo = motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            if (intento.Medio == MedioIntentoPago.Orden && ordenes.Disponible())
            {
                var orden = await ordenes.ConsultarAsync(referencia, cancellationToken);
                if (orden is null || orden.Id != referencia || orden.Numero != ordenId.ToString("N"))
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict072, AppResponseCodes.Messages.BusinessErrors.Conflict072);
                }

                return (await checkout.ProcesarOrdenConsultadaAsync(orden, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.PlataformaPanelConciliar, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelConciliar);
            }

            if ((intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) && pasarelaCargos.Disponible())
            {
                var cargo = await pasarelaCargos.ConsultarAsync(referencia, cancellationToken);
                if (cargo is null || cargo.Id != referencia || cargo.OrdenId != ordenId)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict073, AppResponseCodes.Messages.BusinessErrors.Conflict073);
                }

                return (await cargos.ProcesarCargoConsultadoAsync(cargo, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.PlataformaPanelConciliar, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelConciliar);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict074, AppResponseCodes.Messages.BusinessErrors.Conflict074);
        }

        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
    }

    /// <summary>
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos. Nunca reenvía ni anula un
    /// cobro: exige que el operador confirme que revisó el proveedor y, si el intento tiene referencia de Culqi y la
    /// pasarela está disponible, la consulta primero y se niega si el proveedor informa pago o no responde. Un cobro que
    /// llegue después queda para revisión y no activa nada.
    /// </summary>
    /// <param name="operadorId">Operador de plataforma (permiso de resolver pagos y MFA).</param>
    /// <param name="ordenId">Orden del intento.</param>
    /// <param name="solicitud">Motivo y confirmación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
#pragma warning disable S3776 // Cada comprobación responde con su mensaje.
    public async Task<ApiResponse<bool>> CerrarSinPagoAsync(Guid operadorId, Guid ordenId, SolicitudCierreIntento solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (ordenId == Guid.Empty || solicitud is not { ConfirmaSinCobro: true } || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<bool>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation080, AppResponseCodes.Messages.BusinessErrors.Validation080);
        }

        if (opcionesConciliacion is not { HorasGraciaCierre: > 0 and <= 8760 })
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict076, AppResponseCodes.Messages.BusinessErrors.Conflict076);
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound024, AppResponseCodes.Messages.BusinessErrors.NotFound024);
        }

        // Con referencia de Culqi y pasarela disponible, el proveedor tiene la última palabra antes de cerrar.
        if (intento.ReferenciaProveedor is { } referencia)
        {
            try
            {
                if (intento.Medio == MedioIntentoPago.Orden && ordenes.Disponible())
                {
                    var orden = await ordenes.ConsultarAsync(referencia, cancellationToken);
                    // Solo estados que en Culqi indican que la orden ya no se cobró; cualquier otro (incluido uno nuevo) se rechaza.
                    if (orden is null || orden.Id != referencia || orden.Estado is not ("pending" or "expired" or "deleted"))
                    {
                        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict077, AppResponseCodes.Messages.BusinessErrors.Conflict077);
                    }
                }
                else if (intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente && pasarelaCargos.Disponible())
                {
                    var cargo = await pasarelaCargos.ConsultarAsync(referencia, cancellationToken);
                    if (cargo is null || cargo.Id != referencia || cargo.Pagado || cargo.Capturado)
                    {
                        return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict078, AppResponseCodes.Messages.BusinessErrors.Conflict078);
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict079, AppResponseCodes.Messages.BusinessErrors.Conflict079);
            }
        }

        var resultado = await intentos.CerrarSinPagoAsync(ordenId, operadorId, motivo, TimeSpan.FromHours(opcionesConciliacion.HorasGraciaCierre), reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return resultado switch
        {
            ResultadoCierreIntento.Cerrado => ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPanelCerrarIntento, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelCerrarIntento),
            ResultadoCierreIntento.NoEncontrado => ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound024, AppResponseCodes.Messages.BusinessErrors.NotFound024),
            ResultadoCierreIntento.TienePago => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict080, AppResponseCodes.Messages.BusinessErrors.Conflict080),
            ResultadoCierreIntento.NoVencido => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict081, AppResponseCodes.Messages.BusinessErrors.Conflict081),
            ResultadoCierreIntento.OperadorNoValido => ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021),
            _ => ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict082, AppResponseCodes.Messages.BusinessErrors.Conflict082)
        };
    }
}