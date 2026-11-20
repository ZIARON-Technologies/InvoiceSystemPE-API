using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persistencia de enlaces públicos de comprobantes; la búsqueda pública ignora el filtro solo después de validar el token.</summary>
public sealed class EnlacesCompartirComprobantesRepository(AppDbContext db) : IRepositorioEnlacesCompartirComprobantes
{
    /// <inheritdoc />
    public void Agregar(EnlaceCompartirComprobante enlace)
    {
        db.EnlacesCompartirComprobantes.Add(enlace);
    }

    /// <inheritdoc />
    public Task<EnlaceCompartirComprobante> ObtenerAsync(long id, CancellationToken cancellationToken = default)
    {
        return db.EnlacesCompartirComprobantes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<EnlaceCompartirComprobante> ObtenerPublicoAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.EnlacesCompartirComprobantes.IgnoreQueryFilters()
            .Include(x => x.Comprobante).ThenInclude(x => x.Empresa)
            .FirstOrDefaultAsync(x => x.HashToken == hashToken, cancellationToken);
    }

    /// <inheritdoc />
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}