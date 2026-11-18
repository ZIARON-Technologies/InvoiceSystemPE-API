using System.Reflection;

namespace InvoiceSystemPE.Application;

/// <summary>
/// Referencia al ensamblado de la capa Application (casos de uso, DTOs y validaciones).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{

    /// <summary>
    /// Almacena el estado asociado a Assembly.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}