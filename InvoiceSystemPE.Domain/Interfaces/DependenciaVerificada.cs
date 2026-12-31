namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de comprobar una dependencia externa.</summary>
/// <param name="Nombre">Nombre de la dependencia (por ejemplo, <c>baseDatos</c>).</param>
/// <param name="Disponible">Indica si respondió a tiempo.</param>
public sealed record DependenciaVerificada(string Nombre, bool Disponible);