using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Clientes de la empresa activa: el filtro por empresa de <see cref="AppDbContext"/> se aplica solo.</summary>
public sealed class CustomerRepository(AppDbContext db) : ICustomerRepository
{

    /// <summary>
    /// Define el valor constante WithoutAccents.
    /// </summary>
    private const string WithoutAccents = "Latin1_General_CI_AI";

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(List<Customer> Items, int Total)> SearchAsync(string text, bool includeInactive, int page, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Customers.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.Active);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var pattern = $"%{text.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            var searched = text.Trim().ToUpperInvariant();
            // La intercalación sin tildes es de SQL Server; la base en memoria de las pruebas compara en mayúsculas.
            query = db.Database.IsRelational()
                ? query.Where(c =>
                    EF.Functions.Like(c.DocumentNumber, pattern)
                    || EF.Functions.Like(EF.Functions.Collate(c.Name, WithoutAccents), pattern))
                : query.Where(c => c.DocumentNumber.Contains(searched) || c.Name.Contains(searched, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Customer> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Customers.FirstOrDefaultAsync(c => c.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsDocumentAsync(string documentType, string number, int? except, CancellationToken cancellationToken = default)
    {
        return db.Customers.AnyAsync(c => c.IdentityDocumentType == documentType && c.DocumentNumber == number && c.Id != except, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Customer> GetByDocumentAsync(string documentType, string number, CancellationToken cancellationToken = default)
    {
        return db.Customers.FirstOrDefaultAsync(c => c.IdentityDocumentType == documentType && c.DocumentNumber == number, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="customer">Datos del cliente que realiza la solicitud.</param>
    public void Add(Customer customer)
    {
        db.Customers.Add(customer);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}