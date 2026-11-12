using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Identity;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Hash de contraseñas con el algoritmo de ASP.NET Core Identity (PBKDF2 con HMAC-SHA512, sal aleatoria y
/// 100 000 iteraciones). El hash guarda su versión, así que se puede endurecer más adelante sin migrar.
/// </summary>
public sealed class HasherClave : IHasherClave
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Usuario = new();

    public string Generar(string clave) => Hasher.HashPassword(Usuario, clave);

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