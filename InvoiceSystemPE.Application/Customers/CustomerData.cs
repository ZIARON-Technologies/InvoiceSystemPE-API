namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Datos para registrar o editar un cliente.
/// </summary>
public sealed record CustomerData(
    string DocumentType,
    string DocumentNumber,
    string Name,
    string Address,
    string Email,
    string Phone);