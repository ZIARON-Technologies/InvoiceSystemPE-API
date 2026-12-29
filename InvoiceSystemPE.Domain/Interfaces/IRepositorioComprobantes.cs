using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Filtros de la lista de comprobantes. Todos son opcionales.
/// </summary>
/// <param name="TipoDocumento">Catálogo 01: 01 factura, 03 boleta…</param>
/// <param name="Estado">Estado en SUNAT.</param>
/// <param name="Desde">Fecha de emisión desde (inclusive).</param>
/// <param name="Hasta">Fecha de emisión hasta (inclusive).</param>
/// <param name="Texto">Serie-número (<c>F001-25</c>), número de documento o nombre del cliente. Una serie-número también
/// encuentra los documentos relacionados: las notas que modifican ese comprobante y el comprobante que modifica esa nota.</param>
/// <param name="Situacion">Notas o anulación del comprobante.</param>
public sealed record FiltroComprobantes(
    string TipoDocumento = null,
    EstadoComprobante? Estado = null,
    DateOnly? Desde = null,
    DateOnly? Hasta = null,
    string Texto = null,
    SituacionComprobanteFiltro? Situacion = null);

/// <summary>
/// Comprobantes. Las consultas de la API ven solo la empresa activa; el Worker recorre todas las empresas
/// (el contexto de datos aplica o quita el filtro según <see cref="IEmpresaActual"/>).
/// </summary>
public interface IRepositorioComprobantes
{
    /// <summary>
    /// Página de comprobantes, del más reciente al más antiguo (sin ítems).
    /// </summary>
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(List<Comprobante> Items, int Total)> BuscarAsync(FiltroComprobantes filtro, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>El comprobante con sus ítems y cuotas (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Comprobante> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas emitidas para un comprobante, de la más reciente a la más antigua.
    /// </summary>
    /// <param name="documentoModificadoId">Valor de entrada 'documentoModificadoId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Comprobante>> ListarNotasAsync(long documentoModificadoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Última solicitud de anulación y notas vigentes de cada comprobante (para el listado y el detalle).
    /// </summary>
    /// <param name="ids">Comprobantes.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La situación de los comprobantes que tienen anulación o notas (los demás no aparecen).</returns>
    Task<Dictionary<long, SituacionComprobanteDatos>> ObtenerSituacionAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default);

    /// <summary>El comprobante creado antes con la misma clave de idempotencia, o <c>null</c>.</summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Comprobante> ObtenerPorClaveIdempotenciaAsync(string clave, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprobantes (su <c>IdPublico</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
    /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
    /// </summary>
    /// <param name="ahoraUtc">Valor de entrada 'ahoraUtc'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Guid>> ListarPorEnviarAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default);

    /// <summary>El comprobante con sus ítems, cuotas, empresa y credencial (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Comprobante> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<List<Comprobante>> ListarArchivosAsync(DateOnly desde, DateOnly hasta, int maximo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas de anticipo aceptadas de un cliente, en una moneda, que todavía no se descontaron en otra factura
    /// (o cuya factura final fue rechazada o anulada).
    /// </summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente.</param>
    /// <param name="moneda">Moneda.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles, del más antiguo al más reciente.</returns>
    Task<List<Comprobante>> ListarAnticiposDisponiblesAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default);

    /// <summary>
    /// Última factura o boleta emitida al cliente (sin anticipos, borradores, rechazados ni anulados), con sus ítems.
    /// </summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El comprobante, o nulo si no hay ventas previas al cliente.</returns>
    Task<Comprobante> UltimaVentaClienteAsync(string clienteNumeroDocumento, CancellationToken cancellationToken = default);

    /// <summary>Ítems más vendidos desde una fecha en la moneda indicada, con el precio de su última venta.</summary>
    /// <param name="moneda">Moneda de las ventas.</param>
    /// <param name="desde">Fecha de emisión mínima (hora de Perú).</param>
    /// <param name="maximo">Cantidad máxima de ítems.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Ítems del más vendido al menos vendido.</returns>
    Task<List<ItemFrecuente>> ItemsFrecuentesAsync(string moneda, DateTime desde, int maximo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si la factura de anticipo ya se descontó en una factura vigente.
    /// </summary>
    /// <param name="anticipoId">Id interno de la factura de anticipo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Verdadero si ya se usó.</returns>
    Task<bool> AnticipoAplicadoAsync(long anticipoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inicia una transacción en la base de datos. Cada cambio que se guarde hasta <see cref="ITransaccion.ConfirmarAsync"/>
    /// se confirma junto; si no se confirma, se deshace al liberar la transacción.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ITransaccion> IniciarTransaccionAsync(CancellationToken cancellationToken = default);

    /// <summary>Bloquea la cuenta durante la comprobación de cuota y el registro del comprobante.</summary>
    Task BloquearCuentaAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bloquea la cuenta dueña de la empresa durante la transacción (el mismo bloqueo que la emisión): así un pedido de
    /// baja repetido, o una nota emitida al mismo tiempo, esperan a que termine el otro y ven su resultado.
    /// </summary>
    /// <param name="empresaId">Empresa del comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se obtiene el bloqueo.</returns>
    Task BloquearCuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    void Agregar(Comprobante comprobante);

    /// <summary>
    /// Agrega una línea a la bitácora de envíos a SUNAT.
    /// </summary>
    /// <param name="envio">Valor de entrada 'envio'.</param>
    void RegistrarEnvio(EnvioSunat envio);

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Transacción de base de datos. Si se libera sin confirmar, se deshace.
/// </summary>
public interface ITransaccion : IAsyncDisposable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task ConfirmarAsync(CancellationToken cancellationToken = default);
}