namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes dinámicos para filtros y comprobantes.</summary>
    public static class ValidationDetails
    {
        /// <summary>Indica los orígenes admitidos.</summary>
        public static string ChooseOrigin(string allowed)
        {
            return $"Elige un origen válido: {allowed}.";
        }

        /// <summary>Indica los tipos admitidos.</summary>
        public static string ChooseType(string allowed)
        {
            return $"Elige un tipo válido: {allowed}.";
        }

        /// <summary>Indica los resultados admitidos.</summary>
        public static string ChooseResult(string allowed)
        {
            return $"Elige un resultado válido: {allowed}.";
        }

        /// <summary>Indica el plazo y la fecha mínima de emisión.</summary>
        public static string EmissionDateLimit(int days, string minimumDate)
        {
            return $"SUNAT solo acepta comprobantes con hasta {days} días de atraso: elige una fecha desde el {minimumDate}.";
        }

        /// <summary>Indica el prefijo esperado para la serie de guía.</summary>
        public static string GuideSeriesPrefix(string prefix)
        {
            return $"La serie de la guía debe tener cuatro caracteres y empezar con {prefix}.";
        }

        /// <summary>Solicita el identificador del ticket de soporte.</summary>
        public static string SupportTicket(int maximum)
        {
            return $"Indica el número de ticket (máximo {maximum} caracteres, sin comillas).";
        }
    }
}