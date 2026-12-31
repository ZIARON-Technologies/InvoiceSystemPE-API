namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de disponibilidad y validación adicionales.</summary>
    public static class Availability
    {
        /// <summary>Mensaje PlanConsultationFailed.</summary>
        public const string PlanConsultationFailed = "No se puede consultar ese plan.";

        /// <summary>Mensaje RenewalConsultationFailed.</summary>
        public const string RenewalConsultationFailed = "No se pudo consultar la renovación.";


        /// <summary>Mensaje GuideXmlUnavailable.</summary>
        public const string GuideXmlUnavailable = "Esta guía todavía no tiene XML firmado.";

        /// <summary>Mensaje GuideCdrUnavailable.</summary>
        public const string GuideCdrUnavailable = "SUNAT todavía no entregó el CDR de esta guía.";

        /// <summary>Mensaje DocumentXmlUnavailable.</summary>
        public const string DocumentXmlUnavailable = "Este comprobante todavía no tiene XML.";

        /// <summary>Mensaje DocumentCdrUnavailable.</summary>
        public const string DocumentCdrUnavailable = "SUNAT todavía no ha entregado la constancia de este comprobante.";

        /// <summary>Mensaje SunatCredentialsRequired.</summary>
        public const string SunatCredentialsRequired = "Falta configurar el certificado digital y el usuario SOL de la empresa.";

        /// <summary>Mensaje RenewalCalculationFailed.</summary>
        public const string RenewalCalculationFailed = "No se pudo calcular la renovación.";

        /// <summary>Mensaje PlanUnavailable.</summary>
        public const string PlanUnavailable = "No se puede contratar el plan solicitado.";

        /// <summary>Mensaje InvalidSeriesFormat.</summary>
        public const string InvalidSeriesFormat = "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.";

        /// <summary>Mensaje CheckAuthenticatorClock.</summary>
        public const string CheckAuthenticatorClock = " Revisa también que la hora de tu teléfono sea automática.";

        /// <summary>Mensaje ServiceNotReady.</summary>
        public const string ServiceNotReady = "El servicio todavía no está listo: una o más dependencias no responden.";
    }
}