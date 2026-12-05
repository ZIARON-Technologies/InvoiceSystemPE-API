namespace InvoiceSystemPE.Application.Comun;

/// <summary>Teléfonos: formato internacional E.164 para el proveedor y versión enmascarada para mostrar.</summary>
public static class Telefonos
{
    /// <summary>Código de país por defecto (Perú) para los números escritos sin él.</summary>
    private const string PrefijoPeru = "51";

    /// <summary>
    /// Convierte el teléfono del perfil a E.164 (+51987654321). Acepta celulares peruanos de 9 dígitos que empiezan
    /// con 9 (con o sin 51 delante) y números con "+" y código de país. Devuelve <see langword="null"/> si no es válido.
    /// </summary>
    /// <param name="telefono">Teléfono como lo escribió el usuario.</param>
    /// <returns>El número en E.164, o null.</returns>
    public static string AE164(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return null;
        }

        var internacional = telefono.TrimStart().StartsWith('+');
        var digitos = new string([.. telefono.Where(char.IsAsciiDigit)]);
        if (!internacional && digitos.Length == 9 && digitos[0] == '9')
        {
            return $"+{PrefijoPeru}{digitos}";
        }

        if (!internacional && digitos.Length == 11 && digitos.StartsWith(PrefijoPeru, StringComparison.Ordinal) && digitos[2] == '9')
        {
            return $"+{digitos}";
        }

        if (internacional && digitos.Length is >= 8 and <= 15 && digitos[0] != '0')
        {
            return $"+{digitos}";
        }

        return null;
    }

    /// <summary>Muestra solo los tres últimos dígitos (••• ••• 321). Null si no hay teléfono.</summary>
    /// <param name="telefono">Teléfono del perfil.</param>
    /// <returns>El teléfono enmascarado, o null.</returns>
    public static string Enmascarar(string telefono)
    {
        var digitos = telefono is null ? string.Empty : new string([.. telefono.Where(char.IsAsciiDigit)]);
        return digitos.Length < 3 ? null : $"••• ••• {digitos[^3..]}";
    }
}