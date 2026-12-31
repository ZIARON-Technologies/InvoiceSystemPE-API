using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>
/// Hash de mentira: suficiente para probar el flujo (el real se prueba aparte).
/// </summary>
internal sealed class FakeHasher : IPasswordHasher
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Generate(string password)
    {
        return "hash:" + password;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool Verify(string hash, string password)
    {
        return hash == "hash:" + password;
    }
}