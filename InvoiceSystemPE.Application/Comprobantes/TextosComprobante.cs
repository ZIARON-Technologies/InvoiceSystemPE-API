using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Nombres para el usuario de los tipos y estados de comprobante, importes con su signo y situación del comprobante:
/// lo comparten el listado, el panel y los reportes para que digan lo mismo.
/// </summary>
public static class TextosComprobante
{
    /// <summary>Nombre del tipo ("Factura electrónica").</summary>
    /// <param name="tipo">Catálogo 01.</param>
    /// <returns>El nombre.</returns>
    public static string Tipo(string tipo)
    {
        return tipo switch
        {
            TipoDocumento.Factura => AppResponseMessages.DocumentLabels.Invoice,
            TipoDocumento.Boleta => AppResponseMessages.DocumentLabels.Receipt,
            TipoDocumento.NotaCredito => AppResponseMessages.DocumentLabels.CreditNote,
            TipoDocumento.NotaDebito => AppResponseMessages.DocumentLabels.DebitNote,
            _ => AppResponseMessages.DocumentLabels.ElectronicDocument
        };
    }

    /// <summary>Estado en palabras del usuario ("Aceptado con observaciones").</summary>
    /// <param name="estado">Estado interno.</param>
    /// <returns>El texto.</returns>
    public static string Estado(EstadoComprobante estado)
    {
        return estado switch
        {
            EstadoComprobante.Aceptado => AppResponseMessages.DocumentLabels.StatusAccepted,
            EstadoComprobante.AceptadoConObservaciones => AppResponseMessages.DocumentLabels.StatusAcceptedWithObservations,
            EstadoComprobante.Rechazado => AppResponseMessages.DocumentLabels.StatusRejected,
            EstadoComprobante.Anulado => AppResponseMessages.DocumentLabels.StatusVoided,
            EstadoComprobante.ErrorEnvio => AppResponseMessages.DocumentLabels.StatusSendError,
            EstadoComprobante.Enviado => AppResponseMessages.DocumentLabels.StatusSent,
            _ => AppResponseMessages.DocumentLabels.StatusPending
        };
    }

    /// <summary>Si cuenta como venta: aceptado por SUNAT (con o sin observaciones).</summary>
    /// <param name="estado">Estado.</param>
    /// <returns><c>true</c> si es venta.</returns>
    public static bool EsVenta(EstadoComprobante estado)
    {
        return estado is EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones;
    }

    /// <summary>Si espera respuesta de SUNAT (por enviar, enviado o con error de envío que se reintenta).</summary>
    /// <param name="estado">Estado.</param>
    /// <returns><c>true</c> si está pendiente.</returns>
    public static bool EsPendiente(EstadoComprobante estado)
    {
        return estado is EstadoComprobante.PendienteEnvio or EstadoComprobante.Enviado or EstadoComprobante.ErrorEnvio;
    }

    /// <summary>Importe con signo para sumar ventas: la nota de crédito resta.</summary>
    /// <param name="tipo">Catálogo 01.</param>
    /// <param name="total">Total del comprobante.</param>
    /// <returns>El importe con signo.</returns>
    public static decimal ImporteNeto(string tipo, decimal total)
    {
        return tipo == TipoDocumento.NotaCredito ? -total : total;
    }

    /// <summary>Situación para el panel: anulación pedida, notas que lo modifican y documento que modifica.</summary>
    /// <param name="estado">Estado del comprobante.</param>
    /// <param name="documentoModificado">En una nota, el comprobante que modifica ("F001-00000001").</param>
    /// <param name="datos">Situación leída de la base; <c>null</c> si no tiene anulación ni notas.</param>
    /// <returns>La situación.</returns>
    public static SituacionComprobante Situacion(EstadoComprobante estado, string documentoModificado, SituacionComprobanteDatos datos)
    {
        // Ya anulado: el estado lo dice todo. Una anulación aceptada deja el comprobante en Anulado.
        var anulacion = estado == EstadoComprobante.Anulado ? null : datos?.EstadoAnulacion switch
        {
            EstadoEnvioLote.Generado or EstadoEnvioLote.Enviado or EstadoEnvioLote.ErrorEnvio => "EnProceso",
            EstadoEnvioLote.Rechazado => "Rechazada",
            _ => null
        };

        return new SituacionComprobante(anulacion, anulacion is null ? null : datos.LoteAnulacion, anulacion is null ? null : datos.MensajeAnulacion,
            datos?.NotasCredito ?? 0, datos?.NotasDebito ?? 0, documentoModificado);
    }
}