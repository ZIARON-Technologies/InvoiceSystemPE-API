using System.Reflection;

namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Referencia al ensamblado de la capa Sunat (XML UBL 2.1, firma digital, envío a SUNAT/OSE y CDR).
/// Se usa para registrar servicios por ensamblado y en las pruebas de arquitectura.
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
