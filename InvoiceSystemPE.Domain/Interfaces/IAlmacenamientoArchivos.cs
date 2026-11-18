namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Guarda los archivos de los comprobantes (XML firmado y CDR). Hoy en una carpeta local; en Azure, en Blob Storage.
/// Las rutas son relativas y usan <c>/</c> como separador (por ejemplo <c>20123456789/2027/01/20123456789-01-F001-1.xml</c>).
/// </summary>
public interface IAlmacenamientoArchivos
{
    /// <summary>
    /// Guarda (o reemplaza) el archivo en la ruta indicada.
    /// </summary>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="contenido">Valor de entrada 'contenido'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default);

    /// <summary>Lee el archivo; <c>null</c> si no existe.</summary>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default);
}