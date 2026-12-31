namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Guarda los archivos de los comprobantes (XML firmado y CDR). Hoy en una carpeta local; en Azure, en Blob Storage.
/// Las rutas son relativas y usan <c>/</c> como separador (por ejemplo <c>20123456789/2027/01/20123456789-01-F001-1.xml</c>).
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Guarda (o reemplaza) el archivo en la ruta indicada.
    /// </summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="content">Valor de entrada 'content'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Lee el archivo; <c>null</c> si no existe.</summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default);
}