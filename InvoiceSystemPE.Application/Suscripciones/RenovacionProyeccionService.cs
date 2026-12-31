using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula la renovación autorizada de forma informativa sin reservar ni cobrar.</summary>
public sealed class RenovacionProyeccionService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioAutorizacionesRenovacion autorizaciones, ICotizacionCambioService cotizaciones, IRepositorioCupones cupones, OpcionesTarjetasPago opciones) : IRenovacionProyeccionService
{
    /// <summary>Proyecta el siguiente período y contrasta el importe con el límite aceptado.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<ProyeccionRenovacion>> ConsultarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return ApiResponse<ProyeccionRenovacion>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden043, AppResponseCodes.Messages.BusinessErrors.Forbidden043);
        }

        var cuenta = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var autorizacion = cuenta is null ? null : await autorizaciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (autorizacion is null)
        {
            return ApiResponse<ProyeccionRenovacion>.NotFound(AppResponseMessages.BusinessErrors.NotFound035, AppResponseCodes.Messages.BusinessErrors.NotFound035);
        }

        var actual = await suscripciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (actual?.PeriodoContratado is null || actual.PeriodoContratado.Id != autorizacion.PeriodoContratadoId || autorizacion.TarjetaPago?.Estado != EstadoTarjetaPago.Activa || autorizacion.TarjetaPago.TarjetaProtegida is null || !opciones.RenovacionPublicada() || autorizacion.VersionCondiciones != opciones.VersionCondicionesRenovacion || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion())
        {
            return ApiResponse<ProyeccionRenovacion>.Conflict(AppResponseMessages.BusinessErrors.Conflict147, AppResponseCodes.Messages.BusinessErrors.Conflict147);
        }

        if (actual.PeriodoContratado.PropuestaPersonalizadaId is not null)
        {
            var periodo = actual.PeriodoContratado;
            var precio = CondicionesRenovacionPersonalizada.Precio(periodo, usuarioId);
            if (precio is null || periodo.Ciclo != autorizacion.Ciclo || periodo.Moneda != autorizacion.Moneda)
            {
                return ApiResponse<ProyeccionRenovacion>.Conflict(AppResponseMessages.BusinessErrors.Conflict148, AppResponseCodes.Messages.BusinessErrors.Conflict148);
            }

            var fin = periodo.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
            var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuenta.Value, periodo.Id, cancellationToken);
            var descuento = promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio.Value, promocion.InicioUtc, periodo.Fin, fin).Descuento;
            var importe = precio.Value - descuento;
            return ApiResponse<ProyeccionRenovacion>.Ok(new ProyeccionRenovacion(periodo.Fin, fin, precio.Value, descuento, importe, autorizacion.ImporteMaximo, autorizacion.Moneda, importe <= autorizacion.ImporteMaximo, false), AppResponseMessages.EndpointOperations.RenovacionAutorizacionProyectar, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionProyectar);
        }

        var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioId, new SolicitudCotizacionCambio(autorizacion.CodigoPlan, autorizacion.Ciclo, true), cancellationToken);
        if (!cotizacion.Status)
        {
            return ApiResponse<ProyeccionRenovacion>.Conflict(cotizacion.Message ?? AppResponseMessages.Availability.RenewalCalculationFailed, cotizacion.MessageCode ?? (cotizacion.Message is null ? AppResponseCodes.Messages.Availability.RenewalCalculationFailed : null));
        }

        var valor = cotizacion.Value;
        if (valor.CodigoPlan != autorizacion.CodigoPlan || valor.Ciclo != autorizacion.Ciclo || valor.ImporteReferencial < 0 || actual.PeriodoContratado.Moneda != autorizacion.Moneda)
        {
            return ApiResponse<ProyeccionRenovacion>.Conflict(AppResponseMessages.BusinessErrors.Conflict149, AppResponseCodes.Messages.BusinessErrors.Conflict149);
        }

        return ApiResponse<ProyeccionRenovacion>.Ok(new ProyeccionRenovacion(valor.InicioPropuesto, valor.FinPropuesto, valor.PrecioPeriodo, valor.DescuentoPromocional, valor.ImporteReferencial, autorizacion.ImporteMaximo, autorizacion.Moneda, valor.ImporteReferencial <= autorizacion.ImporteMaximo, false), AppResponseMessages.EndpointOperations.RenovacionAutorizacionProyectar, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionProyectar);
    }
}