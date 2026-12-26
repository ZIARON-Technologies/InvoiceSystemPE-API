using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de resúmenes diarios y comunicaciones de baja de la empresa activa.
/// </summary>
public interface IRepositorioLotesSunat
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Comprobante> ObtenerComprobanteAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int> SiguienteCorrelativoAsync(int empresaId, DateOnly fecha, bool baja, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el comprobante ya tiene una anulación (baja o resumen) sin respuesta final de SUNAT.
    /// </summary>
    /// <param name="comprobanteId">Comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si hay una anulación en proceso.</returns>
    Task<bool> AnulacionEnProcesoAsync(long comprobanteId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resumen">Valor de entrada 'resumen'.</param>
    void Agregar(ResumenDiario resumen);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    void Agregar(ComunicacionBaja baja);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<LoteSunatDetalle> ObtenerAsync(string identificador, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<ResumenDiario>> ListarResumenesPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<ComunicacionBaja>> ListarBajasPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Fila de la lista de lotes que se expone al panel, sin datos SOL ni contenido firmado.
/// </summary>
public sealed record LoteSunatResumen(string Identificador, string Tipo, DateOnly FechaReferencia, DateOnly FechaGeneracion,
    EstadoEnvioLote Estado, string Ticket, string SunatCodigo, string SunatMensaje)
{
    /// <summary>Comprobantes que incluye el lote (para saber qué se anula sin abrirlo).</summary>
    public IReadOnlyList<ComprobanteLote> Comprobantes { get; init; } = [];

    /// <summary>Fecha y hora en que se pidió la anulación (hora de Perú).</summary>
    public DateTime FechaSolicitud { get; init; }

    /// <summary>Fecha y hora de la respuesta final de SUNAT (hora de Perú); <c>null</c> si aún no responde.</summary>
    public DateTime? FechaRespuesta { get; init; }
}

/// <summary>
/// Comprobante incluido en un resumen o una baja.
/// </summary>
/// <param name="TipoDocumento">Catálogo 01 (01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito).</param>
/// <param name="SerieNumero">Serie y número con 8 dígitos ("F001-00000003").</param>
public sealed record ComprobanteLote(string TipoDocumento, string SerieNumero);

/// <summary>
/// Detalle del lote con sus comprobantes asociados.
/// </summary>
public sealed record LoteSunatDetalle(string Identificador, string Tipo, DateOnly FechaReferencia, DateOnly FechaGeneracion,
    EstadoEnvioLote Estado, string Ticket, string SunatCodigo, string SunatMensaje, IReadOnlyList<string> Comprobantes);