namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de integraciones y proveedores.</summary>
    public static class ProviderMessages
    {
        /// <summary>Mensaje DocumentAccepted.</summary>
        public const string DocumentAccepted = "SUNAT aceptó el comprobante. Ya es válido y puedes entregarlo a tu cliente.";

        /// <summary>Mensaje CancellationAccepted: SUNAT aceptó la baja o el resumen que anula comprobantes.</summary>
        public const string CancellationAccepted = "SUNAT aceptó la anulación. El comprobante quedó anulado.";

        /// <summary>Mensaje GuideRejected.</summary>
        public const string GuideRejected = "SUNAT rechazó la GRE.";

        /// <summary>Mensaje NoErrorDetail.</summary>
        public const string NoErrorDetail = "SUNAT respondió con un error sin detalle.";

        /// <summary>Mensaje AdditionalAuthentication.</summary>
        public const string AdditionalAuthentication = "El proveedor requiere un flujo adicional de autenticación 3DS o devolvió un cargo incompleto.";

        /// <summary>Mensaje IncompleteCharge.</summary>
        public const string IncompleteCharge = "Culqi devolvió un cargo incompleto o incompatible.";

        /// <summary>Mensaje NotAvailable.</summary>
        public const string NotAvailable = "No disponible";
    }
}