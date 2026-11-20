using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de enlaces temporales para compartir comprobantes.</summary>
public interface IRepositorioEnlacesCompartirComprobantes
{
    /// <summary>Agrega un enlace que se guardará con la siguiente confirmación.</summary>
    /// <param name="enlace">Enlace temporal.</param>
    void Agregar(EnlaceCompartirComprobante enlace);

    /// <summary>Busca un enlace de la empresa activa por identificador interno.</summary>
    /// <param name="id">Identificador interno.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    Task<EnlaceCompartirComprobante> ObtenerAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Busca públicamente por hash, incluyendo su comprobante y empresa.</summary>
    /// <param name="hashToken">Hash SHA-256 del token recibido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El enlace o <c>null</c>.</returns>
    Task<EnlaceCompartirComprobante> ObtenerPublicoAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>Persiste altas, revocaciones y accesos.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}