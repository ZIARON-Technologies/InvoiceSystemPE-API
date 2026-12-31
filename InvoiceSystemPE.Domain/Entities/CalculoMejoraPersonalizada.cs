namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Calcula una mejora inmediata sin alterar el período ni generar cargos.</summary>
public static class CalculoMejoraPersonalizada
{
    /// <summary>Devuelve crédito y costo cuando la propuesta conserva los beneficios contratados.</summary>
    public static (decimal Credito, decimal Costo)? Calcular(PeriodoContratado periodo, PropuestaPlanPersonalizado propuesta, DateTime instante)
    {
        if (periodo is null || propuesta is null || periodo.BloqueadoPorPago || periodo.Inicio > instante || periodo.Fin <= instante || periodo.Fin <= periodo.Inicio
            || periodo.Moneda != propuesta.Moneda || periodo.Ciclo != propuesta.Ciclo || (periodo.ValorParaCredito ?? periodo.Importe) < 0
            || (periodo.PrecioReferenciaCiclo ?? periodo.Importe) < 0 || propuesta.Precio <= (periodo.PrecioReferenciaCiclo ?? periodo.Importe)
            || !ConservaLimite(periodo.MaxEmpresas, propuesta.MaxEmpresas) || !ConservaLimite(periodo.MaxUsuarios, propuesta.MaxUsuarios)
            || !ConservaLimite(periodo.MaxComprobantesMes, propuesta.MaxComprobantes) || periodo.PermiteApi && !propuesta.PermiteApi)
        {
            return null;
        }

        var proporcion = (decimal)(periodo.Fin - instante).Ticks / (periodo.Fin - periodo.Inicio).Ticks;
        var credito = decimal.Round((periodo.ValorParaCredito ?? periodo.Importe) * proporcion, 2, MidpointRounding.AwayFromZero);
        var costo = decimal.Round(propuesta.Precio * proporcion, 2, MidpointRounding.AwayFromZero);
        return credito > costo ? null : (credito, costo);
    }

    private static bool ConservaLimite(int? anterior, int? destino)
    {
        return destino is null || anterior is not null && destino >= anterior;
    }
}