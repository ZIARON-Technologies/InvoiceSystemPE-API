using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simula el precio de una mejora personalizada inmediata sin crear una orden.</summary>
public sealed class CotizacionPropuestaInmediataService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioSolicitudesPlanPersonalizado solicitudes, TimeProvider reloj)
{
    /// <summary>Calcula el crédito proporcional y el costo de la propuesta aceptada.</summary>
    public async Task<Resultado<CotizacionPropuestaInmediata>> ConsultarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty)
        {
            return Resultado<CotizacionPropuestaInmediata>.Invalido("solicitud", "Indica una solicitud válida.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return Resultado<CotizacionPropuestaInmediata>.Prohibido("Solo el propietario puede consultar cambios de la cuenta.");
        }

        var cuenta = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var propuesta = cuenta is null ? null : await solicitudes.ObtenerPropuestaAsync(cuenta.Value, solicitudId, cancellationToken);
        var actual = cuenta is null ? null : await suscripciones.VigenteAsync(cuenta.Value, cancellationToken);
        var periodo = actual?.PeriodoContratado;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (propuesta is null || propuesta.AceptadoPor != usuarioId || propuesta.AceptadoEl is null || propuesta.AceptadoEl > ahora || propuesta.VenceEl <= ahora || propuesta.ReemplazadaEl is not null || propuesta.Solicitud.RetiradaEl is not null
            || actual?.Estado != EstadoSuscripcion.Activa || periodo is null || periodo.BloqueadoPorPago || periodo.Inicio > ahora || periodo.Fin <= ahora || periodo.Fin <= periodo.Inicio
            || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin)
        {
            return Resultado<CotizacionPropuestaInmediata>.Conflicto("La propuesta o el período no permiten una mejora inmediata. Puedes consultar el cambio al finalizar.");
        }

        if (await suscripciones.CreditoObservadoAsync(cuenta.Value, periodo.Id, cancellationToken))
        {
            return Resultado<CotizacionPropuestaInmediata>.Conflicto("El crédito tiene una devolución registrada y requiere revisión antes de una mejora inmediata.");
        }

        var calculo = CalculoMejoraPersonalizada.Calcular(periodo, propuesta, ahora);
        if (calculo is null)
        {
            return Resultado<CotizacionPropuestaInmediata>.Conflicto("Los límites, el ciclo o el saldo no permiten una mejora inmediata. Consulta el cambio al finalizar o solicita asistencia.");
        }

        var (credito, costo) = calculo.Value;
        return Resultado<CotizacionPropuestaInmediata>.Ok(new CotizacionPropuestaInmediata(propuesta.IdPublico, ahora, periodo.Fin, propuesta.Precio, credito, costo, costo - credito));
    }

}