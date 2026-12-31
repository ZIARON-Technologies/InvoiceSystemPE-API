namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría DashboardAlerts.</summary>
        public static class DashboardAlerts
        {
            /// <summary>Código de la alerta Rejected.</summary>
            public const string Rejected = "DashboardAlerts.Rejected";

            /// <summary>Código de la alerta Pending.</summary>
            public const string Pending = "DashboardAlerts.Pending";

            /// <summary>Código de la alerta CertificateExpiresAt.</summary>
            public const string CertificateExpiresAt = "DashboardAlerts.CertificateExpiresAt";


            /// <summary>Código del mensaje CertificateTitle.</summary>
            public const string CertificateTitle = "DashboardAlerts.CertificateTitle";

            /// <summary>Código del mensaje PendingTitle.</summary>
            public const string PendingTitle = "DashboardAlerts.PendingTitle";

            /// <summary>Código del mensaje RejectedTitle.</summary>
            public const string RejectedTitle = "DashboardAlerts.RejectedTitle";
        }
    }
}