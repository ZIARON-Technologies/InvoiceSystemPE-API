using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Series de numeración de la empresa activa (el filtro por empresa lo aplica el contexto de datos).
/// </summary>
public interface IRepositorioSeries
{
    /// <summary>
    /// Todas las series, ordenadas por tipo de documento y código.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Serie>> ListarAsync(string tipoDocumento, CancellationToken cancellationToken = default);

    /// <summary>La serie del tipo y código indicados (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Serie> ObtenerAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Si la serie ya tiene algún comprobante emitido.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> TieneComprobantesAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suma 1 al último número de la serie y devuelve el nuevo número. Debe llamarse dentro de una transacción
    /// (<see cref="IRepositorioComprobantes.IniciarTransaccionAsync"/>): la fila de la serie queda bloqueada hasta
    /// confirmar, así dos emisiones a la vez nunca toman el mismo número, y si la emisión falla el número se libera
    /// (no quedan saltos).
    /// </summary>
    /// <param name="serieId">Valor de entrada 'serieId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int> TomarSiguienteNumeroAsync(int serieId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="serie">Valor de entrada 'serie'.</param>
    void Agregar(Serie serie);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}