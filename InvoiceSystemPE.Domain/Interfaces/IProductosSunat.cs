namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta del catálogo N.° 25 (código de producto SUNAT). La fuente es la tabla maestra <c>ProductoSunat</c>.</summary>
public interface IProductosSunat
{
    /// <summary>
    /// Valida el código como lo hace SUNAT (ERR-3496): 8 dígitos, al menos a nivel de clase y existente
    /// en el catálogo, salvo los valores genéricos "00000000" y "99999999".
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> EsValidoAsync(string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<string> DescripcionAsync(string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca por texto (sin distinguir mayúsculas ni tildes) o por inicio de código.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default);
}