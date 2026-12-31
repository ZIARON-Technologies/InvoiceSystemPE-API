namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprueba que un período conserve la propuesta que autoriza su renovación.</summary>
public static class CondicionesRenovacionPersonalizada
{
    /// <summary>Devuelve el precio por ciclo si la propuesta fue aceptada y sus beneficios siguen vigentes.</summary>
    public static decimal? Precio(PeriodoContratado periodo, Guid titular)
    {
        var propuesta = periodo?.PropuestaPersonalizada;
        if (periodo?.PropuestaPersonalizadaId is null || propuesta?.Solicitud is null || propuesta.Id != periodo.PropuestaPersonalizadaId
            || propuesta.Solicitud.CuentaId != periodo.CuentaId || propuesta.Solicitud.RetiradaEl is not null || propuesta.ReemplazadaEl is not null
            || propuesta.AceptadoPor != titular || propuesta.AceptadoEl is null || propuesta.PrecioRenovacion is null or <= 0
            || propuesta.PlanBaseId != periodo.Suscripcion.PlanId || propuesta.CodigoPlanBase != periodo.CodigoPlan || propuesta.NombrePlanBase != periodo.NombrePlan
            || propuesta.Ciclo != periodo.Ciclo || propuesta.Moneda != periodo.Moneda || propuesta.MaxEmpresas != periodo.MaxEmpresas
            || propuesta.MaxUsuarios != periodo.MaxUsuarios || propuesta.MaxComprobantes != periodo.MaxComprobantesMes || propuesta.PermiteApi != periodo.PermiteApi)
        {
            return null;
        }

        return propuesta.PrecioRenovacion;
    }
}