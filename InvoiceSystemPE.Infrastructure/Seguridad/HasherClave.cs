using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Identity;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Hash de contraseñas con el algoritmo de ASP.NET Core Identity (PBKDF2 con HMAC-SHA512, sal aleatoria y
/// 100 000 iteraciones). El hash guarda su versión, así que se puede endurecer más adelante sin migrar.
/// </summary>
public sealed class HasherClave : IHasherClave
{

    /// <summary>
    /// Almacena el estado asociado a Hasher.
    /// </summary>
    private static readonly PasswordHasher<object> Hasher = new();

    /// <summary>
    /// Almacena el estado asociado a Usuario.
    /// </summary>
    private static readonly object Usuario = new();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Generar(string clave)
    {
        return Hasher.HashPassword(Usuario, clave);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool Verificar(string hash, string clave)
    {
        try
        {
            return Hasher.VerifyHashedPassword(Usuario, hash, clave) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}