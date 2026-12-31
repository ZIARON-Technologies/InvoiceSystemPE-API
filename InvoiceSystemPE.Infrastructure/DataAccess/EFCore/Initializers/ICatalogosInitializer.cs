namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

/// <summary>Filas agregadas por la carga inicial de catálogos SUNAT.</summary>
/// <param name="Catalogos">Catálogos agregados.</param>
/// <param name="Items">Ítems de catálogo agregados.</param>
/// <param name="Productos">Productos SUNAT agregados.</param>
/// <param name="Ubigeos">Ubigeos agregados.</param>
public sealed record ResultadoCargaCatalogos(int Catalogos, int Items, int Productos, int Ubigeos);

/// <summary>
/// Contrato de la carga inicial de las tablas maestras de catálogos SUNAT. Solo agrega lo que falta, así que se puede
/// ejecutar en cada inicio.
/// </summary>
public interface ICatalogosInitializer
{
    /// <summary>Agrega los catálogos, ítems, productos y ubigeos oficiales que aún no están en la base.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Cantidad de filas agregadas por tabla.</returns>
    Task<ResultadoCargaCatalogos> CargarAsync(CancellationToken cancellationToken = default);
}