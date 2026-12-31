namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Motivo que se comunica al titular al cerrar una solicitud comercial.</summary>
public sealed record CustomPlanClosingRequest(string Reason);