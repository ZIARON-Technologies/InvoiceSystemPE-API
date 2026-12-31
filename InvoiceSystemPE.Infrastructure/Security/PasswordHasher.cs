using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Identity;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Hash de contraseñas con el algoritmo de ASP.NET Core Identity (PBKDF2 con HMAC-SHA512, sal aleatoria y
/// 100 000 iteraciones). El hash guarda su versión, así que se puede endurecer más adelante sin migrar.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{

    /// <summary>
    /// Almacena el estado asociado a Hasher.
    /// </summary>
    private static readonly PasswordHasher<object> Hasher = new();

    /// <summary>
    /// Almacena el estado asociado a Usuario.
    /// </summary>
    private static readonly object User = new();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Generate(string password)
    {
        return Hasher.HashPassword(User, password);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool Verify(string hash, string password)
    {
        try
        {
            return Hasher.VerifyHashedPassword(User, hash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}