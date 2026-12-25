namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de mensajes dinámicos de validación tributaria.</summary>
    public static class DomainTemplates
    {
        /// <summary>Etiqueta visible de un ítem numerado desde uno.</summary>
        public const string ItemLabel = "Ítem {0}";

        /// <summary>Plantilla FreeItemValue.</summary>
        public const string FreeItemValue = "{0}: en una operación gratuita el valor unitario debe ser 0 (el valor referencial va en el precio).";

        /// <summary>Plantilla PositiveItemValue.</summary>
        public const string PositiveItemValue = "{0}: el valor unitario debe ser mayor a cero.";

        /// <summary>Plantilla InstallmentsAboveTotal.</summary>
        public const string InstallmentsAboveTotal = "La suma de las cuotas ({0:0.00}) supera el importe total ({1:0.00}).";

        /// <summary>Plantilla InstallmentsAboveNet.</summary>
        public const string InstallmentsAboveNet = "La suma de las cuotas ({0:0.00}) supera el monto neto pendiente de pago ({1:0.00}), que descuenta la detracción y la retención.";


        /// <summary>Plantilla de validación Message001.</summary>
        public const string Message001 = "Ítem {0}: en una exportación todos los ítems van como \"Exportación\".";

        /// <summary>Plantilla de validación Message002.</summary>
        public const string Message002 = "Ítem {0}: \"Exportación\" solo se usa cuando el tipo de operación es una exportación.";

        /// <summary>Plantilla de validación Message003.</summary>
        public const string Message003 = "No se admite el tipo de comprobante '{0}'.";

        /// <summary>Plantilla de validación Message004.</summary>
        public const string Message004 = "El tipo de operación '{0}' no existe o no está vigente en el catálogo 51 de SUNAT.";

        /// <summary>Plantilla de validación Message005.</summary>
        public const string Message005 = "Ítem {0}: el tipo de afectación del IGV '{1}' no existe o no está vigente en el catálogo 07 de SUNAT.";

        /// <summary>Plantilla de validación Message006.</summary>
        public const string Message006 = "Ítem {0}: el código de producto SUNAT '{1}' no es válido. Debe tener 8 dígitos, existir en el catálogo 25 y no ser un código general; si no lo conoce, déjelo vacío.";

        /// <summary>Plantilla de validación Message007.</summary>
        public const string Message007 = "El RUC del emisor '{0}' no es válido.";

        /// <summary>Plantilla de validación Message008.</summary>
        public const string Message008 = "La serie '{0}' no es válida: {1}.";

        /// <summary>Plantilla de validación Message009.</summary>
        public const string Message009 = "La moneda '{0}' no está soportada. Use {1}.";

        /// <summary>Plantilla de validación Message010.</summary>
        public const string Message010 = "Una boleta por más de {0:0.00} debe identificar al cliente con su documento y su nombre.";

        /// <summary>Plantilla de validación Message011.</summary>
        public const string Message011 = "El RUC del cliente '{0}' no es válido.";

        /// <summary>Plantilla de validación Message012.</summary>
        public const string Message012 = "{0}: la descripción es obligatoria, de hasta 500 caracteres y sin saltos de línea.";

        /// <summary>Plantilla de validación Message013.</summary>
        public const string Message013 = "{0}: la cantidad debe ser mayor a cero.";

        /// <summary>Plantilla de validación Message014.</summary>
        public const string Message014 = "{0}: la unidad de medida '{1}' no es válida (por ejemplo NIU para unidades o ZZ para servicios).";

        /// <summary>Plantilla de validación Message015.</summary>
        public const string Message015 = "{0}: el tipo de afectación del IGV '{1}' no está soportado.";

        /// <summary>Plantilla de validación Message016.</summary>
        public const string Message016 = "{0}: el precio unitario debe ser mayor a cero.";

        /// <summary>Plantilla de validación Message017.</summary>
        public const string Message017 = "{0}: los importes no pueden ser negativos ni tener más de 2 decimales.";

        /// <summary>Plantilla de validación Message018.</summary>
        public const string Message018 = "{0}: una operación exonerada o inafecta no lleva IGV.";

        /// <summary>Plantilla de validación Message019.</summary>
        public const string Message019 = "{0}: el IGV ({1:0.00}) no corresponde a su valor de venta ({2:0.00}) con la tasa de {3:0.##}%.";

        /// <summary>Plantilla de validación Message020.</summary>
        public const string Message020 = "{0}: el código de producto SUNAT debe tener 8 dígitos y no ser un código general (terminado en 0000).";

        /// <summary>Plantilla de validación Message021.</summary>
        public const string Message021 = "La tasa del IGV ({0:0.##}%) no es una de las que acepta SUNAT: {1}.";

        /// <summary>Plantilla de validación Message022.</summary>
        public const string Message022 = "El IGV total ({0:0.00}) no corresponde a la base gravada ({1:0.00}) con la tasa de {2:0.##}%.";

        /// <summary>Plantilla de validación Message023.</summary>
        public const string Message023 = "El precio de venta ({0:0.00}) no coincide con el valor de venta más el IGV ({1:0.00}).";

        /// <summary>Plantilla de validación Message024.</summary>
        public const string Message024 = "El importe total ({0:0.00}) no coincide con el precio de venta ({1:0.00}) menos los anticipos ({2:0.00}).";

        /// <summary>Plantilla de validación Message025.</summary>
        public const string Message025 = "El importe total ({0:0.00}) no coincide con el valor de venta ({1:0.00}) más los impuestos ({2:0.00}).";

        /// <summary>Plantilla de validación Message026.</summary>
        public const string Message026 = "La suma del valor de venta de los ítems ({0:0.00}) menos el descuento global ({1:0.00}) no coincide con el total del comprobante ({2:0.00}).";
    }
}