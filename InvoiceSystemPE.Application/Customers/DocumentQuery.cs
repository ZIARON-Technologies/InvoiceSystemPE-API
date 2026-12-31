namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Resultado de buscar un cliente por su documento al emitir.
/// </summary>
/// <param name="Source">Si es un cliente registrado o un dato del padrón público.</param>
/// <param name="PublicId">Cliente registrado; <c>null</c> si los datos vienen de SUNAT o RENIEC.</param>
/// <param name="DocumentType">Catálogo 06.</param>
/// <param name="DocumentNumber">Número limpio.</param>
/// <param name="Name">Nombre o razón social.</param>
/// <param name="Address">Dirección, si se conoce.</param>
/// <param name="Email">Correo (solo clientes registrados).</param>
/// <param name="Notice">Advertencia para el usuario (por ejemplo, RUC dado de baja o no habido), o <c>null</c>.</param>
public sealed record DocumentQuery(
    SourceQuery Source,
    Guid? PublicId,
    string DocumentType,
    string DocumentNumber,
    string Name,
    string Address,
    string Email,
    string Notice);