using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>
/// Alertas por correo para los administradores de cada empresa. Hoy: certificado digital por vencer (a 30, 7 y 1 día
/// y el mismo día), porque sin certificado vigente no se puede emitir. Cada aviso sale una sola vez por empresa y día
/// (queda en la auditoría), aunque el proceso corra varias veces.
/// </summary>
public interface IAlertasCorreoService
{
    /// <summary>Revisa y envía las alertas que correspondan hoy.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántos correos se enviaron.</returns>
    Task<int> EnviarPendientesAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class AlertasCorreoService(
    IRepositorioPanel panel,
    IRegistroAuditoria auditoria,
    IServicioCorreo correo,
    TimeProvider reloj,
    ILogger<AlertasCorreoService> logger) : IAlertasCorreoService
{
    /// <summary>Días antes del vencimiento en que se avisa.</summary>
    private static readonly int[] DiasAviso = [30, 7, 1, 0];

    /// <summary>Ruta de la pantalla del certificado en la aplicación.</summary>
    private const string RutaCertificado = "/configuracion/certificado";

    /// <inheritdoc />
    public async Task<int> EnviarPendientesAsync(CancellationToken cancellationToken = default)
    {
        if (!correo.Disponible)
        {
            return 0;
        }

        var hoy = HoraPeru.Hoy(reloj);
        var inicioHoyUtc = hoy.ToDateTime(TimeOnly.MinValue) - HoraPeru.DiferenciaUtc;
        var empresas = await panel.CertificadosPorVencerAsync(inicioHoyUtc, inicioHoyUtc.AddDays(DiasAviso.Max() + 1), cancellationToken);
        var enviados = 0;
        foreach (var empresa in empresas)
        {
            var dias = DateOnly.FromDateTime(empresa.CertificadoVence + HoraPeru.DiferenciaUtc).DayNumber - hoy.DayNumber;
            var accion = $"alerta.certificado-{dias}d";
            if (!DiasAviso.Contains(dias) || empresa.Administradores.Count == 0
                || await auditoria.ExisteAsync(empresa.EmpresaId, accion, inicioHoyUtc, cancellationToken))
            {
                continue;
            }

            var unidad = dias == 1 ? AppResponseMessages.NotificationEmail.Day : AppResponseMessages.NotificationEmail.Days;
            var mensaje = dias == 0
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.CertificateExpiresToday, empresa.RazonSocial)
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.NotificationEmail.CertificateExpiresIn, empresa.RazonSocial, dias, unidad);
            foreach (var (destino, nombre) in empresa.Administradores)
            {
                try
                {
                    await correo.EnviarAsync(new CorreoAlerta(destino, nombre, AppResponseMessages.NotificationEmail.CertificateTitle, mensaje, RutaCertificado), cancellationToken);
                    enviados++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message017, empresa.EmpresaId);
                }
            }

            await auditoria.RegistrarAsync(new Auditoria
            {
                CuentaId = empresa.CuentaId,
                EmpresaId = empresa.EmpresaId,
                Accion = accion,
                Entidad = nameof(EmpresaCredencial),
                Fecha = reloj.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }

        return enviados;
    }
}