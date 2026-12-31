namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de mensajes de SUNAT.</summary>
    public static class SunatTemplates
    {
        /// <summary>Plantilla AcceptedWithObservations.</summary>
        public const string AcceptedWithObservations = "SUNAT aceptó el comprobante con {0} observación(es). Es válido y puedes entregarlo; revisa las observaciones para evitarlas en los próximos.";

        /// <summary>Plantilla HttpError.</summary>
        public const string HttpError = "SUNAT devolvió el error HTTP {0}.";

        /// <summary>Plantilla UnknownCode.</summary>
        public const string UnknownCode = "SUNAT respondió con el código {0}.";

        /// <summary>Plantilla CodeDescription.</summary>
        public const string CodeDescription = "SUNAT: {0} (código {1}).";
    }
}