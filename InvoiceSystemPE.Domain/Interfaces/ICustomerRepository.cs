using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Clientes de la empresa activa (el filtro por empresa lo aplica el contexto de datos).
/// </summary>
public interface ICustomerRepository
{
    /// <summary>
    /// Por documento o nombre (sin distinguir tildes ni mayúsculas), ordenados por nombre.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(List<Customer> Items, int Total)> SearchAsync(string text, bool includeInactive, int page, int size, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Customer> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExistsDocumentAsync(string documentType, string number, int? except, CancellationToken cancellationToken = default);

    /// <summary>El cliente de la empresa activa con ese documento (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Customer> GetByDocumentAsync(string documentType, string number, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="customer">Datos del cliente que realiza la solicitud.</param>
    void Add(Customer customer);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}