namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta del catálogo N.° 25 (código de producto SUNAT). La fuente es la tabla maestra <c>ProductoSunat</c>.</summary>
public interface IProductosSunat
{
    /// <summary>
    /// Valida el código como lo hace SUNAT (ERR-3496): 8 dígitos, al menos a nivel de clase y existente
    /// en el catálogo, salvo los valores genéricos "00000000" y "99999999".
    /// </summary>
    Task<bool> EsValidoAsync(string? codigo, CancellationToken cancellationToken = default);

    Task<string?> DescripcionAsync(string? codigo, CancellationToken cancellationToken = default);

    /// <summary>Busca por texto (sin distinguir mayúsculas ni tildes) o por inicio de código.</summary>
    Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default);
}
