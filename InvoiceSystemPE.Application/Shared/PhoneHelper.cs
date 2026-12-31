namespace InvoiceSystemPE.Application.Shared;

/// <summary>Teléfonos: formato internacional E.164 para el proveedor y versión enmascarada para mostrar.</summary>
public static class PhoneHelper
{
    /// <summary>Código de país por defecto (Perú) para los números escritos sin él.</summary>
    private const string PeruPrefix = "51";

    /// <summary>
    /// Convierte el teléfono del perfil a E.164 (+51987654321). Acepta celulares peruanos de 9 dígitos que empiezan
    /// con 9 (con o sin 51 delante) y números con "+" y código de país. Devuelve <see langword="null"/> si no es válido.
    /// </summary>
    /// <param name="phone">Teléfono como lo escribió el usuario.</param>
    /// <returns>El número en E.164, o null.</returns>
    public static string ToE164(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var international = phone.TrimStart().StartsWith('+');
        var digits = new string([.. phone.Where(char.IsAsciiDigit)]);
        if (!international && digits.Length == 9 && digits[0] == '9')
        {
            return $"+{PeruPrefix}{digits}";
        }

        if (!international && digits.Length == 11 && digits.StartsWith(PeruPrefix, StringComparison.Ordinal) && digits[2] == '9')
        {
            return $"+{digits}";
        }

        if (international && digits.Length is >= 8 and <= 15 && digits[0] != '0')
        {
            return $"+{digits}";
        }

        return null;
    }

    /// <summary>Muestra solo los tres últimos dígitos (••• ••• 321). Null si no hay teléfono.</summary>
    /// <param name="phone">Teléfono del perfil.</param>
    /// <returns>El teléfono enmascarado, o null.</returns>
    public static string Mask(string phone)
    {
        var digits = phone is null ? string.Empty : new string([.. phone.Where(char.IsAsciiDigit)]);
        return digits.Length < 3 ? null : $"••• ••• {digits[^3..]}";
    }
}