namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Textos de las alertas del panel.</summary>
    public static class DashboardAlerts
    {
        /// <summary>Título de alerta por comprobantes rechazados.</summary>
        public const string RejectedTitle = "Comprobantes rechazados";

        /// <summary>Título de alerta por envíos pendientes.</summary>
        public const string PendingTitle = "Envíos pendientes";

        /// <summary>Título de alerta por vencimiento del certificado.</summary>
        public const string CertificateTitle = "Certificado próximo a vencer";

        /// <summary>Indica la cantidad de comprobantes rechazados.</summary>
        public static string Rejected(int count)
        {
            return $"Tienes {count} comprobante(s) rechazado(s) que requieren revisión.";
        }

        /// <summary>Indica la cantidad de comprobantes pendientes de SUNAT.</summary>
        public static string Pending(int count)
        {
            return $"Hay {count} comprobante(s) esperando respuesta o reintento de SUNAT.";
        }

        /// <summary>Indica cuántos días restan de vigencia del certificado.</summary>
        public static string CertificateExpiresAt(int days)
        {
            return $"Tu certificado digital vence en {days} día(s). Renuévalo para no interrumpir la emisión.";
        }
    }
}