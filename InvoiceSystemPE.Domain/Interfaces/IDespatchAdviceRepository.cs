using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de guías de remisión de la empresa activa.
/// </summary>
public interface IDespatchAdviceRepository
{
    /// <summary>Busca guías paginadas de la empresa activa.</summary>
#pragma warning disable S107
    Task<(List<DespatchAdvice> Items, int Total)> SearchAsync(DespatchAdviceType? type, DespatchAdviceStatus? status, DateOnly? from, DateOnly? until, string search, int page, int size, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Obtiene una guía con sus bienes trasladados.</summary>
    Task<DespatchAdvice> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Guía de la empresa activa registrada con esa clave de idempotencia, o null.</summary>
    Task<DespatchAdvice> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una guía con su empresa y credenciales para firmarla, enviarla o imprimirla. Respeta el filtro de empresa:
    /// en la API solo devuelve guías de la empresa activa; el Worker quita el filtro antes de procesar la cola.
    /// </summary>
    Task<DespatchAdvice> GetForSendAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Comprobantes (su <c>PublicId</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
    /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
    /// </summary>
    /// <param name="nowUtc">Valor de entrada 'nowUtc'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Guid>> ListBySendAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default);

    /// <summary>Agrega una nueva guía.</summary>
    void Add(DespatchAdvice despatchAdvice);

    /// <summary>Guarda los cambios.</summary>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}