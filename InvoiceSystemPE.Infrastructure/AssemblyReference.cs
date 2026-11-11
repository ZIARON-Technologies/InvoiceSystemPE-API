using System.Reflection;

namespace InvoiceSystemPE.Infrastructure;

/// <summary>
/// Referencia al ensamblado de la capa Infrastructure (EF Core, repositorios, almacenamiento, Key Vault y correo).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
