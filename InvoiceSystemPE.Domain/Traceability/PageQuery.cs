namespace InvoiceSystemPE.Domain.Traceability;

/// <summary>Página de una consulta sin contar el total (evita recorrer tablas grandes): indica si hay una página siguiente.</summary>
/// <typeparam name="T">Tipo de los registros.</typeparam>
/// <param name="Items">Registros de la página.</param>
/// <param name="PageNumber">Página.</param>
/// <param name="Size">Registros por página.</param>
/// <param name="NextHas">Hay más registros después de esta página.</param>
public sealed record PageQuery<T>(IReadOnlyList<T> Items, int PageNumber, int Size, bool NextHas);