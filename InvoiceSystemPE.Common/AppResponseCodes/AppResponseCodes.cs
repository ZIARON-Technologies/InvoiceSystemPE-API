using System.Reflection;

namespace InvoiceSystemPE.Common;

/// <summary>Códigos estables utilizados en las respuestas de la API.</summary>
public static partial class AppResponseCodes
{
    /// <summary>Operación prohibida.</summary>
    public const string Forbidden = "403";

    /// <summary>Conflicto con el estado actual.</summary>
    public const string Conflict = "409";

    /// <summary>La solicitud supera el tamaño permitido.</summary>
    public const string PayloadTooLarge = "413";

    /// <summary>Se excedió el límite de solicitudes.</summary>
    public const string TooManyRequests = "429";

    /// <summary>Error inesperado del servidor.</summary>
    public const string InternalError = "500";

    /// <summary>El servicio no está disponible.</summary>
    public const string ServiceUnavailable = "503";

    /// <summary>La sesión fue reemplazada por otro inicio de sesión.</summary>
    public const string SessionReplacedError = "sesion-reemplazada";

    /// <summary>El desafío de autenticación venció.</summary>
    public const string ChallengeExpired = "desafio-vencido";

    /// <summary>El correo de la cuenta aún no está confirmado.</summary>
    public const string EmailUnconfirmedError = "correo-sin-confirmar";

    /// <summary>La empresa seleccionada cambió en otra pestaña.</summary>
    public const string CompanyChangedError = "empresa-cambiada";

    /// <summary>La operación requiere reautenticación.</summary>
    public const string ReauthenticationRequired = "reautenticacion-requerida";

    /// <summary>La solicitud no procede de un origen autorizado.</summary>
    public const string OriginNotAllowed = "origen-no-permitido";

    /// <summary>Índice de los textos fijos del catálogo por su código estable.</summary>
    private static readonly Dictionary<string, string> MessageCodes = BuildMessageCodes();

    /// <summary>Obtiene el código del mensaje fijo; devuelve null cuando el texto no está catalogado.</summary>
    public static string FindMessageCode(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return null;
        }

        return MessageCodes.TryGetValue(message, out var code) ? code : null;
    }

    /// <summary>Construye el índice sin modificar los mensajes ni los códigos HTTP existentes.</summary>
    private static Dictionary<string, string> BuildMessageCodes()
    {
        var codes = new Dictionary<string, string>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var category in typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public).OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            foreach (var field in category.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                if (field.IsLiteral && field.FieldType == typeof(string) && field.GetRawConstantValue() is string message
                    && !ambiguous.Contains(message) && !codes.TryAdd(message, $"{category.Name}.{field.Name}"))
                {
                    codes.Remove(message);
                    ambiguous.Add(message);
                }
            }
        }

        return codes;
    }

    /// <summary>Identificadores estables de los mensajes centralizados.</summary>
    public static partial class Messages
    {
    }
}