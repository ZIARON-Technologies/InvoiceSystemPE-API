using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Clientes de la empresa activa.
/// </summary>
public interface ICustomerService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    ApiResponse<IReadOnlyList<CatalogOption>> DocumentTypes();

    /// <summary>
    /// Busca un documento para completar el cliente al emitir: primero entre los clientes de la empresa y, si no
    /// está, en SUNAT (RUC) o RENIEC (DNI). 404 si no se encontró en ninguna parte (el usuario escribe los datos).
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DocumentQuery>> QueryDocumentAsync(string documentType, string number, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Page<CustomerDetail>>> SearchAsync(string text, bool includeInactive, int page, int size, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CustomerDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CustomerDetail>> CreateAsync(int companyId, CustomerData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CustomerDetail>> UpdateAsync(Guid publicId, CustomerData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva. Un cliente desactivado no aparece al emitir, pero se conserva su historial.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="active">Valor de entrada 'active'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CustomerDetail>> ChangeStatusAsync(Guid publicId, bool active, CancellationToken cancellationToken = default);
}