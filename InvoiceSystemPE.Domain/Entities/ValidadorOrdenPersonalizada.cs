namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Contrasta una orden con la propuesta aceptada sin confiar en datos del cliente.</summary>
public static class ValidadorOrdenPersonalizada
{
    /// <summary>Comprueba cuenta, aceptación, vigencia y condiciones comerciales.</summary>
    public static bool Coincide(OrdenContratacion orden, Guid usuarioId, DateTime instante, bool permiteImporteCero = false)
    {
        var propuesta = orden?.PropuestaPersonalizada;
        return orden?.PropuestaPersonalizadaId is not null && propuesta?.Solicitud is not null
            && propuesta.Id == orden.PropuestaPersonalizadaId && propuesta.Solicitud.CuentaId == orden.CuentaId && propuesta.Solicitud.RetiradaEl is null
            && propuesta.AceptadoPor == usuarioId && propuesta.AceptadoEl is not null && propuesta.AceptadoEl <= instante
            && propuesta.ReemplazadaEl is null && instante < propuesta.VenceEl
            && (orden.PeriodoOrigenId is null && orden.Importe == propuesta.Precio || orden.PeriodoOrigenId is not null && orden.CambioAceptadoPor == usuarioId && orden.CambioAceptadoEl >= propuesta.AceptadoEl
                && orden.PrecioPeriodoPropuesto == propuesta.Precio && orden.CotizacionVenceEl is not null && orden.CotizacionVenceEl <= propuesta.VenceEl && instante < orden.CotizacionVenceEl
                && (orden.CambioAlFinalizar == true && DuracionCorrecta(orden, propuesta) && orden.CreditoPropuesto == 0 && orden.CostoPropuesto == propuesta.Precio && orden.Importe == propuesta.Precio
                    || orden.CambioAlFinalizar == false && orden.InicioPropuesto is not null && orden.FinPropuesto > orden.InicioPropuesto && orden.CreditoPropuesto >= 0 && orden.CostoPropuesto >= orden.CreditoPropuesto && orden.Importe == orden.CostoPropuesto - orden.CreditoPropuesto))
            && orden.PlanId == propuesta.PlanBaseId && orden.CodigoPlan == propuesta.CodigoPlanBase && orden.NombrePlan == propuesta.NombrePlanBase
            && orden.Ciclo == propuesta.Ciclo.ToString() && (orden.Importe > 0 || permiteImporteCero && orden.Importe == 0)
            && orden.MaxEmpresas == propuesta.MaxEmpresas && orden.MaxUsuarios == propuesta.MaxUsuarios
            && orden.MaxComprobantesMes == propuesta.MaxComprobantes && orden.PermiteApi == propuesta.PermiteApi;
    }

    /// <summary>Verifica que el origen y el cálculo sigan coincidiendo con la orden.</summary>
    public static bool CoincideConPeriodo(OrdenContratacion orden, PeriodoContratado periodo)
    {
        if (orden?.PropuestaPersonalizada is null || periodo is null || periodo.Id != orden.PeriodoOrigenId || periodo.CuentaId != orden.CuentaId || periodo.BloqueadoPorPago)
        {
            return false;
        }

        if (orden.CambioAlFinalizar == true)
        {
            return orden.InicioPropuesto == periodo.Fin && DuracionCorrecta(orden, orden.PropuestaPersonalizada);
        }

        if (orden.CambioAlFinalizar != false || orden.InicioPropuesto is not { } inicio || orden.FinPropuesto != periodo.Fin)
        {
            return false;
        }

        var calculo = CalculoMejoraPersonalizada.Calcular(periodo, orden.PropuestaPersonalizada, inicio);
        return calculo is not null && orden.CreditoPropuesto == calculo.Value.Credito && orden.CostoPropuesto == calculo.Value.Costo && orden.Importe == calculo.Value.Costo - calculo.Value.Credito;
    }

    private static bool DuracionCorrecta(OrdenContratacion orden, PropuestaPlanPersonalizado propuesta)
    {
        if (orden.InicioPropuesto is not { } inicio || orden.FinPropuesto is null)
        {
            return false;
        }

        var fin = propuesta.Ciclo switch
        {
            InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual => inicio.AddMonths(1),
            InvoiceSystemPE.Common.Enums.CicloFacturacion.Anual => inicio.AddYears(1),
            _ => DateTime.MinValue
        };
        return orden.FinPropuesto == fin;
    }
}