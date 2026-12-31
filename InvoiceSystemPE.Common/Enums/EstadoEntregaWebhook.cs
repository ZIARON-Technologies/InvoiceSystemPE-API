namespace InvoiceSystemPE.Common.Enums;

/// <summary>Estado de una entrega de webhook.</summary>
public enum EstadoEntregaWebhook : byte
{
    Pendiente = 1,
    Entregada = 2,
    Reintentando = 3,
    Fallida = 4
}