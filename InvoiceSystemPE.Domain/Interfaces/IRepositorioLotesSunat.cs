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
    EstadoEnvioLote Estado, string Ticket, string SunatCodigo, string SunatMensaje);

/// <summary>
/// Detalle del lote con sus comprobantes asociados.
/// </summary>
public sealed record LoteSunatDetalle(string Identificador, string Tipo, DateOnly FechaReferencia, DateOnly FechaGeneracion,
    EstadoEnvioLote Estado, string Ticket, string SunatCodigo, string SunatMensaje, IReadOnlyList<string> Comprobantes);