namespace InvoiceSystemPE.Application.Documents;

/// <summary>Cliente del comprobante: uno ya registrado (<paramref name="PublicId"/>) o los datos escritos al emitir.</summary>
/// <param name="PublicId">Cliente registrado. Si se envía, los demás campos se ignoran.</param>
/// <param name="DocumentType">Catálogo 06: 6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte, 0 sin documento (solo boleta).</param>
/// <param name="DocumentNumber">Número del documento.</param>
/// <param name="Name">Nombre o razón social.</param>
/// <param name="Address">Dirección (opcional).</param>
/// <param name="Email">Correo para enviarle el comprobante (opcional).</param>
public sealed record DocumentCustomerData(
    Guid? PublicId,
    string DocumentType,
    string DocumentNumber,
    string Name,
    string Address,
    string Email);