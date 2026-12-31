using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>
/// Avisos por correo a los propietarios cuando el período pagado de su plan está por terminar (a 7, 3 y 1 día y el
/// mismo día). No avisa si ya hay un período siguiente contratado. Cada aviso sale una sola vez por cuenta y día
/// (queda en la auditoría), aunque el proceso corra varias veces. No cobra ni renueva nada.
/// </summary>
public interface IAvisosRenovacionService
{
    /// <summary>Revisa y envía los avisos de renovación que correspondan hoy.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántos correos se enviaron.</returns>
    Task<int> EnviarPendientesAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class AvisosRenovacionService(
    IRepositorioAvisosRenovacion avisos,
    IServicioCorreo correo,
    TimeProvider reloj,
    ILogger<AvisosRenovacionService> logger) : IAvisosRenovacionService
{
    /// <summary>Días antes del fin del período en que se avisa.</summary>
    public static readonly IReadOnlyList<int> DiasAviso = [7, 3, 1, 0];

    /// <summary>Ruta de la pantalla del plan en la aplicación.</summary>
    private const string RutaPlan = "/configuracion/plan";

    /// <inheritdoc />
    public async Task<int> EnviarPendientesAsync(CancellationToken cancellationToken = default)
    {
        if (!correo.Disponible)
        {
            return 0;
        }

        var hoy = HoraPeru.Hoy(reloj);
        var inicioHoyUtc = hoy.ToDateTime(TimeOnly.MinValue) - HoraPeru.DiferenciaUtc;
        var suscripciones = await avisos.PorVencerAsync(inicioHoyUtc, inicioHoyUtc.AddDays(DiasAviso.Max() + 1), cancellationToken);
        var enviados = 0;
        foreach (var suscripcion in suscripciones)
        {
            var dias = DateOnly.FromDateTime(suscripcion.Vence + HoraPeru.DiferenciaUtc).DayNumber - hoy.DayNumber;
            var accion = $"alerta.renovacion-{dias}d";
            if (!DiasAviso.Contains(dias) || suscripcion.Propietarios.Count == 0
                || await avisos.AvisoRegistradoAsync(suscripcion.CuentaId, accion, inicioHoyUtc, cancellationToken))
            {
                continue;
            }

            var unidad = dias == 1 ? AppResponseMessages.NotificationEmail.Day : AppResponseMessages.NotificationEmail.Days;
            var mensaje = dias == 0
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.RenewalExpiresToday, suscripcion.NombrePlan)
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.RenewalExpiresIn, suscripcion.NombrePlan, dias, unidad);
            foreach (var (destino, nombre) in suscripcion.Propietarios)
            {
                try
                {
                    await correo.EnviarAsync(new CorreoAlerta(destino, nombre, AppResponseMessages.NotificationEmail.RenewalTitle, mensaje, RutaPlan), cancellationToken);
                    enviados++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message051, suscripcion.CuentaId);
                }
            }

            await avisos.RegistrarAvisoAsync(suscripcion.CuentaId, accion, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        }

        return enviados;
    }
}