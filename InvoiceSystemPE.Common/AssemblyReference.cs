using System.Reflection;

namespace InvoiceSystemPE.Common;

/// <summary>
/// Referencia al ensamblado de la capa Common (enums, constantes y catálogos SUNAT).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
