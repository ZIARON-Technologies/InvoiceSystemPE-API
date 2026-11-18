using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consulta de los catálogos de códigos de SUNAT (Anexo N.° 8). La fuente son las tablas maestras
/// <c>Catalogo</c> y <c>CatalogoSunatItem</c>; quien necesite un catálogo debe pasar por esta interfaz.
/// </summary>
public interface ICatalogosSunat
{
    /// <param name="numero">Número del catálogo con dos dígitos: "01", "07", "51"…</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CatalogoSunat> ObtenerAsync(string numero, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CatalogoSunatItem> BuscarAsync(string numero, string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el código existe, está activo y está vigente en la fecha de emisión.
    /// </summary>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> EsValidoAsync(string numero, string codigo, DateOnly fecha, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a leer las tablas (después de modificar un catálogo).
    /// </summary>
    void Refrescar();
}