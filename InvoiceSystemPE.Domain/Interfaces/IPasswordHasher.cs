namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Hash de contraseñas con sal (nunca se guarda ni se registra la contraseña).
/// </summary>
public interface IPasswordHasher
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    string Generate(string password);

    /// <summary>
    /// Indica si la contraseña coincide con el hash guardado.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    bool Verify(string hash, string password);
}