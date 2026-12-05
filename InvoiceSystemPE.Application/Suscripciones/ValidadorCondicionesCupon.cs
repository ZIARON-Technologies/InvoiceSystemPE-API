using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Contrasta el desglose aceptado con la reserva conservada por el servidor.</summary>
internal static class ValidadorCondicionesCupon
{
    /// <summary>Compara las condiciones sin volver a calcular un precio ya reservado.</summary>
    public static bool Coincide(OrdenContratacion orden, RedencionCupon reserva, CondicionesCupon condiciones)
    {
        if (reserva is null)
        {
            return condiciones is null;
        }

        if (reserva.Cupon is null || reserva.Estado is not (EstadoRedencionCupon.Reservada or EstadoRedencionCupon.Aplicada))
        {
            return false;
        }

        var esperado = Mapear(orden, reserva);
        return esperado == condiciones;
    }

    /// <summary>Proyecta el desglose reservado para mostrarlo al titular.</summary>
    public static CondicionesCupon Mapear(OrdenContratacion orden, RedencionCupon reserva)
    {
        return reserva is null || reserva.Cupon is null ? null : new CondicionesCupon(reserva.Cupon.Codigo, reserva.Porcentaje, orden.Importe + reserva.Descuento, reserva.Descuento, reserva.Cupon.DuracionDias, reserva.Cupon.DuracionMeses, reserva.ReservaVenceEl);
    }
}