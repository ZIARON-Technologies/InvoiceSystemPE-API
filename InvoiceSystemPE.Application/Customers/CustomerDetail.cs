namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Datos de un cliente para el panel.
/// </summary>
public sealed record CustomerDetail(
    Guid PublicId,
    string DocumentType,
    string DocumentNumber,
    string Name,
    string Address,
    string Email,
    string Phone,
    bool Active);