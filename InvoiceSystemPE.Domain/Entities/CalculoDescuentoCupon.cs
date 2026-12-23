using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cálculo proporcional de un cupón sobre los períodos cubiertos por la promoción.</summary>
public static class CalculoDescuentoCupon
{
    /// <summary>Devuelve el descuento y los límites referenciales de cobertura.</summary>
    public static (decimal Descuento, DateTime FinPeriodo, DateTime FinCobertura) Calcular(CuponPromocional cupon, CicloFacturacion ciclo, decimal precio, DateTime inicioUtc)
    {
        var fin = ciclo == CicloFacturacion.Mensual ? inicioUtc.AddMonths(1) : inicioUtc.AddYears(1);
        var (descuento, finCobertura) = CalcularPeriodo(cupon.Porcentaje, cupon.DuracionDias, cupon.DuracionMeses, precio, inicioUtc, inicioUtc, fin);

        return (descuento, fin, finCobertura);
    }

    /// <summary>Calcula la parte del período cubierta desde el inicio original de la promoción.</summary>
    public static (decimal Descuento, DateTime FinCobertura) CalcularPeriodo(decimal porcentaje, int? duracionDias, int? duracionMeses, decimal precio, DateTime inicioPromocionUtc, DateTime inicioPeriodoUtc, DateTime finPeriodoUtc)
    {
        if (porcentaje is < 0 or > 100 || precio < 0 || duracionDias is <= 0 || duracionMeses is <= 0 || duracionDias is not null && duracionMeses is not null || finPeriodoUtc <= inicioPeriodoUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(porcentaje), AppResponseMessages.DomainFailures.InvalidPromotion);
        }

        var finPromocion = DateTime.MaxValue;
        if (duracionDias is { } dias)
        {
            finPromocion = inicioPromocionUtc.AddDays(dias);
        }
        else if (duracionMeses is { } meses)
        {
            finPromocion = inicioPromocionUtc.AddMonths(meses);
        }

        var inicioCobertura = inicioPeriodoUtc > inicioPromocionUtc ? inicioPeriodoUtc : inicioPromocionUtc;
        var finCobertura = finPeriodoUtc < finPromocion ? finPeriodoUtc : finPromocion;
        if (finCobertura <= inicioCobertura)
        {
            return (0, inicioPeriodoUtc);
        }

        var proporcion = (decimal)(finCobertura - inicioCobertura).Ticks / (finPeriodoUtc - inicioPeriodoUtc).Ticks;
        return (decimal.Round(precio * porcentaje / 100m * proporcion, 2, MidpointRounding.AwayFromZero), finCobertura);
    }
}