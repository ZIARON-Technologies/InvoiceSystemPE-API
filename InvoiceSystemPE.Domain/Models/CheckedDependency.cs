namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de comprobar una dependencia externa.</summary>
/// <param name="Name">Nombre de la dependencia (por ejemplo, <c>dataBase</c>).</param>
/// <param name="Available">Indica si respondió a tiempo.</param>
public sealed record CheckedDependency(string Name, bool Available);