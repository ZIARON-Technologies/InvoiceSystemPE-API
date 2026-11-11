using System.Reflection;

namespace InvoiceSystemPE.Domain;

/// <summary>
/// Referencia al ensamblado de la capa Domain (entidades, interfaces y reglas de negocio).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
