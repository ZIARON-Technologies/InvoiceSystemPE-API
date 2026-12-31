namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Fragmentos compartidos de validación y respuestas técnicas.</summary>
    public static class ValidationFragments
    {
        /// <summary>Fragmento YourNames.</summary>
        public const string YourNames = "tus nombres";

        /// <summary>Fragmento YourPossessive.</summary>
        public const string YourPossessive = "tu";

        /// <summary>Fragmento TheirPossessive.</summary>
        public const string TheirPossessive = "su";


        /// <summary>Plantilla PaternalSurname.</summary>
        public const string PaternalSurname = "{0} apellido paterno";

        /// <summary>Plantilla MaternalSurname.</summary>
        public const string MaternalSurname = "{0} apellido materno";


        /// <summary>Fragmento TaxRate.</summary>
        public const string TaxRate = "La tasa del IGV";

        /// <summary>Fragmento GlobalDiscount.</summary>
        public const string GlobalDiscount = "El descuento global";

        /// <summary>Fragmento ItemDiscount.</summary>
        public const string ItemDiscount = "Ítem {0}: el descuento";

        /// <summary>Fragmento Recipient.</summary>
        public const string Recipient = "del destinatario";

        /// <summary>Fragmento Supplier.</summary>
        public const string Supplier = "del proveedor";

        /// <summary>Fragmento Buyer.</summary>
        public const string Buyer = "del comprador";

        /// <summary>Fragmento Sender.</summary>
        public const string Sender = "del remitente";

        /// <summary>Fragmento FreightPayer.</summary>
        public const string FreightPayer = "de quien paga el flete";

        /// <summary>Fragmento Departure.</summary>
        public const string Departure = "de partida";

        /// <summary>Fragmento Arrival.</summary>
        public const string Arrival = "de llegada";

        /// <summary>Fragmento TaxedOperations.</summary>
        public const string TaxedOperations = "operaciones gravadas";

        /// <summary>Fragmento ExemptOperations.</summary>
        public const string ExemptOperations = "operaciones exoneradas";

        /// <summary>Fragmento UnaffectedOperations.</summary>
        public const string UnaffectedOperations = "operaciones inafectas";

        /// <summary>Fragmento FreeOperations.</summary>
        public const string FreeOperations = "operaciones gratuitas";

        /// <summary>Fragmento ExportOperations.</summary>
        public const string ExportOperations = "operaciones de exportación";

        /// <summary>Fragmento Total.</summary>
        public const string Total = "total";

        /// <summary>Fragmento Igv.</summary>
        public const string Igv = "IGV";

        /// <summary>Fragmento Icbper.</summary>
        public const string Icbper = "ICBPER";

        /// <summary>Fragmento ThreeDsRequired.</summary>
        public const string ThreeDsRequired = "El proveedor requiere autenticación 3DS.";
    }
}