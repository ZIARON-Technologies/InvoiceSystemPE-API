using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consulta de los catálogos de códigos de SUNAT (Anexo N.° 8). La fuente son las tablas maestras
/// <c>Catalogo</c> y <c>SunatCatalogDataItem</c>; quien necesite un catálogo debe pasar por esta interfaz.
/// </summary>
public interface ISunatCatalogRepository
{
    /// <param name="number">Número del catálogo con dos dígitos: "01", "07", "51"…</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatCatalogData> GetAsync(string number, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatCatalogDataItem> SearchAsync(string number, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el código existe, está activo y está vigente en la fecha de emisión.
    /// </summary>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> IsValidAsync(string number, string code, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a leer las tablas (después de modificar un catálogo).
    /// </summary>
    void Refresh();
}