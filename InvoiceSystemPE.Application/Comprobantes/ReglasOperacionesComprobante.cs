using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Qué se puede hacer con un comprobante ya emitido: darlo de baja y emitirle notas.
/// </summary>
/// <param name="PuedeAnular">Se puede pedir su baja (comunicación de baja o resumen diario).</param>
/// <param name="MotivoNoAnular">Por qué no se puede dar de baja, para mostrarlo; <c>null</c> si se puede o si no aplica.</param>
/// <param name="AnularHasta">Último día para pedir la baja; <c>null</c> si no aplica.</param>
/// <param name="PuedeEmitirNotaCredito">Admite otra nota de crédito.</param>
/// <param name="PuedeEmitirNotaDebito">Admite otra nota de débito.</param>
/// <param name="MotivoNoNotas">Por qué no admite notas, para mostrarlo; <c>null</c> si las admite o si no aplica.</param>
/// <param name="SaldoNotaCredito">Importe que aún puede cubrir una nota de crédito.</param>
public sealed record AccionesComprobante(
    bool PuedeAnular,
    string MotivoNoAnular,
    DateOnly? AnularHasta,
    bool PuedeEmitirNotaCredito,
    bool PuedeEmitirNotaDebito,
    string MotivoNoNotas,
    decimal SaldoNotaCredito);

/// <summary>
/// Reglas de baja y de notas sobre un comprobante emitido. Las usan el detalle (para mostrar u ocultar acciones) y la API
/// (para rechazar la operación), así ambos dicen lo mismo.
/// </summary>
public static class ReglasOperacionesComprobante
{
    /// <summary>Días calendario, desde la emisión, para dar de baja un comprobante ante SUNAT.</summary>
    public const int DiasPlazoBaja = 7;

    /// <summary>Calcula las acciones permitidas.</summary>
    /// <param name="comprobante">Comprobante emitido.</param>
    /// <param name="datos">Anulación y notas leídas de la base; <c>null</c> si no tiene.</param>
    /// <param name="hoy">Fecha de hoy en Perú.</param>
    /// <returns>Las acciones permitidas y, si no, el motivo.</returns>
    public static AccionesComprobante Evaluar(Comprobante comprobante, SituacionComprobanteDatos datos, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        var aceptado = comprobante.Estado is EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones;
        var enProceso = datos?.EstadoAnulacion is EstadoEnvioLote.Generado or EstadoEnvioLote.Enviado or EstadoEnvioLote.ErrorEnvio;
        if (!aceptado || enProceso)
        {
            // Sin aceptar, anulado o con una baja sin respuesta: nada que ofrecer (el detalle ya explica el estado).
            return new AccionesComprobante(false, null, null, false, false, null, 0);
        }

        var anularHasta = DateOnly.FromDateTime(comprobante.FechaEmision).AddDays(DiasPlazoBaja);
        var anuladoConNota = datos?.AnuladoConNota is not null;
        var motivoNoAnular = MotivoNoAnular(datos, anularHasta, hoy);

        if (TipoDocumento.EsNota(comprobante.TipoDocumento))
        {
            // Una nota se da de baja, pero no recibe notas (SUNAT no admite una nota sobre otra).
            return new AccionesComprobante(motivoNoAnular is null, motivoNoAnular, anularHasta, false, false, null, 0);
        }

        var saldo = Math.Max(0, comprobante.Total - (datos?.TotalNotasCredito ?? 0));
        var motivoNoNotas = anuladoConNota ? AppResponseMessages.BusinessErrors.Conflict182 : null;
        return new AccionesComprobante(motivoNoAnular is null, motivoNoAnular, anularHasta,
            !anuladoConNota && saldo > 0, !anuladoConNota, motivoNoNotas, anuladoConNota ? 0 : saldo);
    }

    /// <summary>Por qué no se puede pedir la baja; <c>null</c> si se puede.</summary>
    /// <param name="datos">Anulación y notas del comprobante.</param>
    /// <param name="anularHasta">Último día del plazo.</param>
    /// <param name="hoy">Fecha de hoy en Perú.</param>
    /// <returns>El mensaje, o <c>null</c>.</returns>
    private static string MotivoNoAnular(SituacionComprobanteDatos datos, DateOnly anularHasta, DateOnly hoy)
    {
        if (datos?.AnuladoConNota is not null)
        {
            return AppResponseMessages.BusinessErrors.Conflict182;
        }

        if (datos is not null && datos.NotasCredito + datos.NotasDebito > 0)
        {
            return AppResponseMessages.BusinessErrors.Conflict181;
        }

        return hoy > anularHasta ? AppResponseMessages.BusinessErrors.Conflict180 : null;
    }
}