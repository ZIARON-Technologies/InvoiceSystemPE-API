using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persistencia de enlaces públicos de comprobantes; la búsqueda pública ignora el filtro solo después de validar el token.</summary>
public sealed class DocumentShareLinkRepository(AppDbContext db) : IDocumentShareLinkRepository
{
    /// <summary>Agrega un enlace que se guardará con la siguiente confirmación.</summary>
    /// <param name="link">Enlace temporal.</param>
    public void Add(DocumentShareLink link)
    {
        db.LinksShareDocuments.Add(link);
    }

    /// <summary>Busca un enlace de la empresa activa por identificador interno.</summary>
    /// <param name="id">Identificador interno.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    public Task<DocumentShareLink> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        return db.LinksShareDocuments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <summary>Busca públicamente por hash, incluyendo su comprobante y empresa.</summary>
    /// <param name="hashToken">Hash SHA-256 del token recibido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    public Task<DocumentShareLink> GetPublicAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.LinksShareDocuments.IgnoreQueryFilters()
            .Include(x => x.Document).ThenInclude(x => x.Company)
            .FirstOrDefaultAsync(x => x.HashToken == hashToken, cancellationToken);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}