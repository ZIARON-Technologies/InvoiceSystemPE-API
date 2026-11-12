using System.Net.Mail;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Reglas para registrar e iniciar sesión. El frontend muestra las mismas reglas al escribir.</summary>
public static class ReglasCuenta
{
    public const int ClaveMinimo = 8;
    public const int ClaveMaximo = 100;
    public const int NombreMaximo = 80;
    public const int CorreoMaximo = 254;

    /// <summary>Intentos fallidos seguidos antes de bloquear la cuenta.</summary>
    public const int IntentosAntesDeBloquear = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    /// <summary>Correo en minúsculas y sin espacios: es el usuario de inicio de sesión.</summary>
    public static string NormalizarCorreo(string? correo) => (correo ?? string.Empty).Trim().ToLowerInvariant();

    public static bool EsCorreoValido(string correo)
    {
        if (correo.Length is 0 or > CorreoMaximo || correo.Contains(' ', StringComparison.Ordinal))
        {
            return false;
        }

        return MailAddress.TryCreate(correo, out var direccion)
            && direccion.Address == correo
            && direccion.Host.Contains('.', StringComparison.Ordinal);
    }

    /// <summary>Mínimo 8 caracteres, con al menos una letra y un número. Devuelve el mensaje de error o null.</summary>
    public static string? ValidarClave(string? clave)
    {
        if (string.IsNullOrEmpty(clave) || clave.Length < ClaveMinimo)
        {
            return $"La contraseña debe tener al menos {ClaveMinimo} caracteres.";
        }

        if (clave.Length > ClaveMaximo)
        {
            return $"La contraseña no puede tener más de {ClaveMaximo} caracteres.";
        }

        if (!clave.Any(char.IsLetter) || !clave.Any(char.IsDigit))
        {
            return "La contraseña debe tener al menos una letra y un número.";
        }

        return null;
    }

    /// <summary>Valida los datos del registro. Las claves del diccionario son los nombres de los campos (camelCase).</summary>
    public static Dictionary<string, string> ValidarRegistro(SolicitudRegistro solicitud, string correo)
    {
        var errores = new Dictionary<string, string>();
        ValidarNombre(errores, "nombres", solicitud.Nombres, "tus nombres");
        ValidarNombre(errores, "apellidos", solicitud.Apellidos, "tus apellidos");

        if (!EsCorreoValido(correo))
        {
            errores["correo"] = "Escribe un correo válido. Ejemplo: nombre@empresa.pe";
        }

        if (ValidarClave(solicitud.Clave) is { } errorClave)
        {
            errores["clave"] = errorClave;
        }

        return errores;
    }

    private static void ValidarNombre(Dictionary<string, string> errores, string campo, string? valor, string texto)
    {
        var limpio = valor?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
        {
            errores[campo] = $"Escribe {texto}.";
        }
        else if (limpio.Length > NombreMaximo)
        {
            errores[campo] = $"Máximo {NombreMaximo} caracteres.";
        }
    }
}