using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de enlaces temporales para compartir comprobantes.</summary>
public interface IDocumentShareLinkRepository
{
    /// <summary>Agrega un enlace que se guardará con la siguiente confirmación.</summary>
    /// <param name="link">Enlace temporal.</param>
    void Add(DocumentShareLink link);

    /// <summary>Busca un enlace de la empresa activa por identificador interno.</summary>
    /// <param name="id">Identificador interno.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    Task<DocumentShareLink> GetAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Busca públicamente por hash, incluyendo su comprobante y empresa.</summary>
    /// <param name="hashToken">Hash SHA-256 del token recibido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    Task<DocumentShareLink> GetPublicAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>Persiste altas, revocaciones y accesos.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}