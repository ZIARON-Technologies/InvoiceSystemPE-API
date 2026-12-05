using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula de forma informativa la cobertura promocional de una renovación del mismo plan.</summary>
public sealed class CotizacionRenovacionPromocionalService(ICotizacionCambioService cambios, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioCupones cupones)
{
    /// <summary>Consulta una renovación sin reservar, cobrar ni modificar la suscripción.</summary>
    public async Task<Resultado<CotizacionRenovacionPromocional>> ConsultarAsync(int empresaId, Guid usuarioId, SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || !solicitud.AlFinalizar)
        {
            return Resultado<CotizacionRenovacionPromocional>.Invalido("solicitud", "La promoción solo se consulta para renovar al finalizar el período.");
        }

        var baseCambio = await cambios.ConsultarAsync(empresaId, usuarioId, solicitud, cancellationToken);
        if (!baseCambio.Exito)
        {
            return Resultado<CotizacionRenovacionPromocional>.Conflicto(baseCambio.Mensaje ?? "No se pudo consultar la renovación.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var actual = cuentaId is null ? null : await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
        var periodo = actual?.PeriodoContratado;
        if (periodo is null || !string.Equals(periodo.CodigoPlan, baseCambio.Valor.CodigoPlan, StringComparison.Ordinal) || periodo.Ciclo != solicitud.Ciclo)
        {
            return Resultado<CotizacionRenovacionPromocional>.Conflicto("La promoción requiere renovar el mismo plan y ciclo.");
        }

        var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuentaId.Value, periodo.Id, cancellationToken);
        if (promocion is null)
        {
            return Resultado<CotizacionRenovacionPromocional>.NoEncontrado("Este período no tiene una promoción aplicable.");
        }

        var cotizacion = baseCambio.Valor;
        var (descuento, finCobertura) = CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, cotizacion.PrecioPeriodo, promocion.InicioUtc, cotizacion.InicioPropuesto, cotizacion.FinPropuesto);
        return Resultado<CotizacionRenovacionPromocional>.Ok(new CotizacionRenovacionPromocional(cotizacion.CodigoPlan, solicitud.Ciclo, cotizacion.InicioPropuesto, cotizacion.FinPropuesto, promocion.Codigo, promocion.Porcentaje, cotizacion.PrecioPeriodo, descuento, cotizacion.PrecioPeriodo - descuento, finCobertura));
    }
}