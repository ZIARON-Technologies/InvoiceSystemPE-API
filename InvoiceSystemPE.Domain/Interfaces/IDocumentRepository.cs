using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Comprobantes. Las consultas de la API ven solo la empresa activa; el Worker recorre todas las empresas
/// (el contexto de datos aplica o quita el filtro según <see cref="ICurrentCompany"/>).
/// </summary>
public interface IDocumentRepository
{
    /// <summary>
    /// Página de comprobantes, del más reciente al más antiguo (sin ítems).
    /// </summary>
    /// <param name="filter">Valor de entrada 'filter'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(List<Document> Items, int Total)> SearchAsync(DocumentFilter filter, int page, int size, CancellationToken cancellationToken = default);

    /// <summary>El comprobante con sus ítems y cuotas (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Document> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas emitidas para un comprobante, de la más reciente a la más antigua.
    /// </summary>
    /// <param name="modifiedDocumentId">Valor de entrada 'modifiedDocumentId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Document>> ListNotesAsync(long modifiedDocumentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Última solicitud de anulación y notas vigentes de cada comprobante (para el listado y el detalle).
    /// </summary>
    /// <param name="ids">Comprobantes.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La situación de los comprobantes que tienen anulación o notas (los demás no aparecen).</returns>
    Task<Dictionary<long, DocumentStateData>> GetStatusAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default);

    /// <summary>El comprobante creado antes con la misma clave de idempotencia, o <c>null</c>.</summary>
    /// <param name="idempotencyKey">Clave de idempotencia (opcional).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Document> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprobantes (su <c>PublicId</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
    /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
    /// </summary>
    /// <param name="nowUtc">Valor de entrada 'nowUtc'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Guid>> ListBySendAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default);

    /// <summary>El comprobante con sus ítems, cuotas, empresa y credencial (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Document> GetForSendAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Comprobantes emitidos en el rango de fechas, con sus archivos, hasta el máximo indicado.
    /// </summary>
    /// <param name="from">Fecha inicial (inclusive).</param>
    /// <param name="until">Fecha final (inclusive).</param>
    /// <param name="max">Cantidad máxima de comprobantes.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los comprobantes.</returns>
    Task<List<Document>> ListFilesAsync(DateOnly from, DateOnly until, int max, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas de anticipo aceptadas de un cliente, en una moneda, que todavía no se descontaron en otra factura
    /// (o cuya factura final fue rechazada o anulada).
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="currency">Moneda.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles, del más antiguo al más reciente.</returns>
    Task<List<Document>> ListAvailablePrepaymentsAsync(string customerDocumentNumber, string currency, CancellationToken cancellationToken = default);

    /// <summary>
    /// Última factura o boleta emitida al cliente (sin anticipos, borradores, rechazados ni anulados), con sus ítems.
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El comprobante, o nulo si no hay ventas previas al cliente.</returns>
    Task<Document> CustomerLastSaleAsync(string customerDocumentNumber, CancellationToken cancellationToken = default);

    /// <summary>Ítems más vendidos desde una fecha en la moneda indicada, con el precio de su última venta.</summary>
    /// <param name="currency">Moneda de las ventas.</param>
    /// <param name="from">Fecha de emisión mínima (hora de Perú).</param>
    /// <param name="max">Cantidad máxima de ítems.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Ítems del más vendido al menos vendido.</returns>
    Task<List<FrequentItem>> FrequentItemsAsync(string currency, DateTime from, int max, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si la factura de anticipo ya se descontó en una factura vigente.
    /// </summary>
    /// <param name="prepaymentId">Id interno de la factura de anticipo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Verdadero si ya se usó.</returns>
    Task<bool> AppliedPrepaymentAsync(long prepaymentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inicia una transacción en la base de datos. Cada cambio que se guarde hasta <see cref="ITransaction.ConfirmAsync"/>
    /// se confirma junto; si no se confirma, se deshace al liberar la transacción.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ITransaction> StartTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Bloquea la cuenta durante la comprobación de cuota y el registro del comprobante.</summary>
    Task BlockAccountAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bloquea la cuenta dueña de la empresa durante la transacción (el mismo bloqueo que la emisión): así un pedido de
    /// baja repetido, o una nota emitida al mismo tiempo, esperan a que termine el otro y ven su resultado.
    /// </summary>
    /// <param name="companyId">Empresa del comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se obtiene el bloqueo.</returns>
    Task BlockCompanyAccountAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    void Add(Document document);

    /// <summary>
    /// Agrega una línea a la bitácora de envíos a SUNAT.
    /// </summary>
    /// <param name="submission">Valor de entrada 'submission'.</param>
    void RegisterSubmission(SunatSubmission submission);

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}