namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes que incorporan datos específicos de la solicitud.</summary>
    public static class Dynamic
    {
        /// <summary>Indica el máximo de caracteres permitido.</summary>
        public static string MaximumCharacters(int maximum)
        {
            return $"Máximo {maximum} caracteres.";
        }

        /// <summary>Indica el máximo de días permitido para una consulta.</summary>
        public static string MaximumDays(int maximum)
        {
            return $"El rango no puede pasar de {maximum} días.";
        }

        /// <summary>Indica que no se encontró el distrito de un punto del traslado.</summary>
        public static string DistrictNotFound(string point)
        {
            return $"No encontramos el distrito del punto {point}.";
        }

        /// <summary>Indica que la serie no está configurada para el comprobante.</summary>
        public static string SeriesNotConfigured(string series)
        {
            return $"No tienes la serie {series} para este tipo de comprobante. Créala en Configuración > Series.";
        }

        /// <summary>Indica que la serie no está activa.</summary>
        public static string SeriesInactive(string series)
        {
            return $"La serie {series} está desactivada.";
        }

        /// <summary>Indica las monedas que se pueden seleccionar.</summary>
        public static string ChooseCurrency(string currencies)
        {
            return $"Elige una moneda: {currencies}.";
        }

        /// <summary>Indica el máximo de ítems por comprobante.</summary>
        public static string MaximumItems(int maximum)
        {
            return $"Un comprobante puede tener hasta {maximum} ítems.";
        }

        /// <summary>Indica que un permiso no se encuentra en el catálogo.</summary>
        public static string PermissionNotFound(string permission)
        {
            return $"El permiso «{permission}» no existe.";
        }

        /// <summary>Solicita ingresar el dato descrito.</summary>
        public static string EnterValue(string description)
        {
            return $"Escribe {description}.";
        }

        /// <summary>Indica que una serie ya existe para el tipo de comprobante.</summary>
        public static string SeriesAlreadyExists(string code, string documentType)
        {
            return $"Ya tienes la serie {code} para {documentType}.";
        }
    }
}