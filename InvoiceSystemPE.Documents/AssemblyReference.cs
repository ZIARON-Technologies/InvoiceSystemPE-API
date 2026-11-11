using System.Reflection;

namespace InvoiceSystemPE.Documents;

/// <summary>
/// Referencia al ensamblado de la capa Documents (representación impresa: PDF A4, ticket y QR).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
