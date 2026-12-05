using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula la renovación autorizada de forma informativa sin reservar ni cobrar.</summary>
public sealed class RenovacionProyeccionService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioAutorizacionesRenovacion autorizaciones, ICotizacionCambioService cotizaciones, IRepositorioCupones cupones, OpcionesTarjetasPago opciones)
{
    /// <summary>Proyecta el siguiente período y contrasta el importe con el límite aceptado.</summary>
#pragma warning disable S3776
    public async Task<Resultado<ProyeccionRenovacion>> ConsultarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return Resultado<ProyeccionRenovacion>.Prohibido("Solo el propietario puede consultar la renovación.");
        }

        var cuenta = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var autorizacion = cuenta is null ? null : await autorizaciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (autorizacion is null)
        {
            return Resultado<ProyeccionRenovacion>.NoEncontrado("No existe una autorización vigente de renovación.");
        }

        var actual = await suscripciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (actual?.PeriodoContratado is null || actual.PeriodoContratado.Id != autorizacion.PeriodoContratadoId || autorizacion.TarjetaPago?.Estado != EstadoTarjetaPago.Activa || autorizacion.TarjetaPago.TarjetaProtegida is null || !opciones.RenovacionPublicada() || autorizacion.VersionCondiciones != opciones.VersionCondicionesRenovacion || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion())
        {
            return Resultado<ProyeccionRenovacion>.Conflicto("El período, la tarjeta o las condiciones cambiaron. Revisa la autorización.");
        }

        if (actual.PeriodoContratado.PropuestaPersonalizadaId is not null)
        {
            var periodo = actual.PeriodoContratado;
            var precio = CondicionesRenovacionPersonalizada.Precio(periodo, usuarioId);
            if (precio is null || periodo.Ciclo != autorizacion.Ciclo || periodo.Moneda != autorizacion.Moneda)
            {
                return Resultado<ProyeccionRenovacion>.Conflicto("La propuesta no tiene condiciones de renovación válidas.");
            }

            var fin = periodo.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
            var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuenta.Value, periodo.Id, cancellationToken);
            var descuento = promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio.Value, promocion.InicioUtc, periodo.Fin, fin).Descuento;
            var importe = precio.Value - descuento;
            return Resultado<ProyeccionRenovacion>.Ok(new ProyeccionRenovacion(periodo.Fin, fin, precio.Value, descuento, importe, autorizacion.ImporteMaximo, autorizacion.Moneda, importe <= autorizacion.ImporteMaximo, false));
        }

        var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioId, new SolicitudCotizacionCambio(autorizacion.CodigoPlan, autorizacion.Ciclo, true), cancellationToken);
        if (!cotizacion.Exito)
        {
            return Resultado<ProyeccionRenovacion>.Conflicto(cotizacion.Mensaje ?? "No se pudo calcular la renovación.");
        }

        var valor = cotizacion.Valor;
        if (valor.CodigoPlan != autorizacion.CodigoPlan || valor.Ciclo != autorizacion.Ciclo || valor.ImporteReferencial < 0 || actual.PeriodoContratado.Moneda != autorizacion.Moneda)
        {
            return Resultado<ProyeccionRenovacion>.Conflicto("El plan o la moneda cambiaron. Revisa la autorización.");
        }

        return Resultado<ProyeccionRenovacion>.Ok(new ProyeccionRenovacion(valor.InicioPropuesto, valor.FinPropuesto, valor.PrecioPeriodo, valor.DescuentoPromocional, valor.ImporteReferencial, autorizacion.ImporteMaximo, autorizacion.Moneda, valor.ImporteReferencial <= autorizacion.ImporteMaximo, false));
    }
}