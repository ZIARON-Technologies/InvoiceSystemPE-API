using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Domain.Exceptions;

/// <summary>
/// El proveedor respondió, con el código y el indicador confirmados en configuración, que el cargo requiere
/// autenticación 3DS y que no se creó. Solo la lanza un adaptador con el contrato configurado.
/// </summary>
public sealed class AuthenticationChallengeException : Exception
{
    /// <summary>Crea la excepción con un mensaje genérico.</summary>
    public AuthenticationChallengeException() : base(AppResponseMessages.ValidationFragments.ThreeDsRequired)
    {
    }

    /// <summary>Crea la excepción con un mensaje.</summary>
    /// <param name="message">Mensaje sin datos del pago.</param>
    public AuthenticationChallengeException(string message) : base(message)
    {
    }

    /// <summary>Crea la excepción con un mensaje y su causa.</summary>
    /// <param name="message">Mensaje sin datos del pago.</param>
    /// <param name="innerException">Causa.</param>
    public AuthenticationChallengeException(string message, Exception innerException) : base(message, innerException)
    {
    }
}