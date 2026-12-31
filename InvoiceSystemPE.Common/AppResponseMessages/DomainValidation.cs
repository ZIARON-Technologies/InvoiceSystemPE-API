namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación de comprobantes y reglas tributarias.</summary>
    public static class DomainValidation
    {
        /// <summary>Mensaje de validación Message001.</summary>
        public const string Message001 = "La boleta electrónica solo admite venta interna.";

        /// <summary>Mensaje de validación Message002.</summary>
        public const string Message002 = "La detracción, la percepción, la retención y los anticipos solo se usan en una factura electrónica.";

        /// <summary>Mensaje de validación Message003.</summary>
        public const string Message003 = "Elige el tipo de operación: venta interna, exportación, detracción o percepción.";

        /// <summary>Mensaje de validación Message004.</summary>
        public const string Message004 = "Una operación sujeta a detracción debe indicar el bien o servicio (catálogo 54).";

        /// <summary>Mensaje de validación Message005.</summary>
        public const string Message005 = "La detracción solo se usa con el tipo de operación \"Sujeta a detracción\".";

        /// <summary>Mensaje de validación Message006.</summary>
        public const string Message006 = "Indica el porcentaje de la detracción (mayor a 0 y hasta 100).";

        /// <summary>Mensaje de validación Message007.</summary>
        public const string Message007 = "Indica tu cuenta de detracciones en el Banco de la Nación (solo números y guiones).";

        /// <summary>Mensaje de validación Message008.</summary>
        public const string Message008 = "Indica el tipo de cambio: la detracción se deposita en soles.";

        /// <summary>Mensaje de validación Message009.</summary>
        public const string Message009 = "El monto de la detracción debe ser mayor a cero.";

        /// <summary>Mensaje de validación Message010.</summary>
        public const string Message010 = "Una operación sujeta a percepción debe indicar el régimen de percepción.";

        /// <summary>Mensaje de validación Message011.</summary>
        public const string Message011 = "La percepción solo se usa con el tipo de operación \"Sujeta a percepción\".";

        /// <summary>Mensaje de validación Message012.</summary>
        public const string Message012 = "Elige el régimen de percepción: venta interna (2 %), combustible (1 %) o agente de percepción (0,5 %).";

        /// <summary>Mensaje de validación Message013.</summary>
        public const string Message013 = "Una factura con percepción se emite al contado.";

        /// <summary>Mensaje de validación Message014.</summary>
        public const string Message014 = "Indica el tipo de cambio: la percepción se calcula en soles.";

        /// <summary>Mensaje de validación Message015.</summary>
        public const string Message015 = "La retención del IGV no se aplica a exportaciones ni a operaciones con detracción o percepción.";

        /// <summary>Mensaje de validación Message016.</summary>
        public const string Message016 = "La retención solo aplica si el cliente es agente de retención (con RUC).";

        /// <summary>Mensaje de validación Message017.</summary>
        public const string Message017 = "Indica el tipo de cambio para saber si la operación supera S/ 700.";

        /// <summary>Mensaje de validación Message018.</summary>
        public const string Message018 = "La retención del IGV solo se aplica a operaciones de más de S/ 700.";

        /// <summary>Mensaje de validación Message019.</summary>
        public const string Message019 = "Una factura de anticipo no puede descontar otros anticipos.";

        /// <summary>Mensaje de validación Message020.</summary>
        public const string Message020 = "Los anticipos superan lo que se está facturando: descuenta solo lo que corresponde a esta venta.";

        /// <summary>Mensaje de validación Message021.</summary>
        public const string Message021 = "Los anticipos superan el importe de la factura.";

        /// <summary>Mensaje de validación Message022.</summary>
        public const string Message022 = "Cada anticipo debe tener un importe mayor a cero.";

        /// <summary>Mensaje de validación Message023.</summary>
        public const string Message023 = "Elige un bien o servicio sujeto a detracción del catálogo 54 de SUNAT.";

        /// <summary>Mensaje de validación Message024.</summary>
        public const string Message024 = "Elige un medio de pago del catálogo 59 de SUNAT.";

        /// <summary>Mensaje de validación Message025.</summary>
        public const string Message025 = "Falta la razón social del emisor.";

        /// <summary>Mensaje de validación Message026.</summary>
        public const string Message026 = "Falta la dirección del domicilio fiscal del emisor.";

        /// <summary>Mensaje de validación Message027.</summary>
        public const string Message027 = "El ubigeo del emisor debe tener 6 dígitos.";

        /// <summary>Mensaje de validación Message028.</summary>
        public const string Message028 = "El código de establecimiento del emisor debe tener 4 dígitos (0000 para el domicilio fiscal).";

        /// <summary>Mensaje de validación Message029.</summary>
        public const string Message029 = "El número del comprobante debe estar entre 1 y 99999999.";

        /// <summary>Mensaje de validación Message030.</summary>
        public const string Message030 = "Falta la fecha de emisión.";

        /// <summary>Mensaje de validación Message031.</summary>
        public const string Message031 = "Falta el importe total en letras o supera los 200 caracteres.";

        /// <summary>Mensaje de validación Message032.</summary>
        public const string Message032 = "El nombre o razón social del cliente debe tener entre 3 y 1500 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message033.</summary>
        public const string Message033 = "En una exportación el cliente es del exterior: identifícalo con su documento tributario del país de origen, carné de extranjería o pasaporte.";

        /// <summary>Mensaje de validación Message034.</summary>
        public const string Message034 = "Una factura solo se puede emitir a un cliente con RUC. Para otros documentos emita una boleta.";

        /// <summary>Mensaje de validación Message035.</summary>
        public const string Message035 = "El DNI del cliente debe tener 8 dígitos.";

        /// <summary>Mensaje de validación Message036.</summary>
        public const string Message036 = "El número de documento del cliente debe tener entre 1 y 15 caracteres, sin espacios.";

        /// <summary>Mensaje de validación Message037.</summary>
        public const string Message037 = "El comprobante debe tener al menos un ítem.";

        /// <summary>Mensaje de validación Message038.</summary>
        public const string Message038 = "El importe total no puede ser negativo.";

        /// <summary>Mensaje de validación Message039.</summary>
        public const string Message039 = "El total de impuestos no coincide con la suma del IGV y el impuesto a las bolsas plásticas.";

        /// <summary>Mensaje de validación Message040.</summary>
        public const string Message040 = "Una factura al contado no lleva cuotas.";

        /// <summary>Mensaje de validación Message041.</summary>
        public const string Message041 = "Una factura al crédito debe tener al menos una cuota.";

        /// <summary>Mensaje de validación Message042.</summary>
        public const string Message042 = "Las cuotas deben numerarse de forma consecutiva desde 1.";

        /// <summary>Mensaje de validación Message043.</summary>
        public const string Message043 = "El monto de cada cuota debe ser mayor a cero y tener hasta 2 decimales.";

        /// <summary>Mensaje de validación Message044.</summary>
        public const string Message044 = "La fecha de vencimiento de cada cuota debe ser posterior a la fecha de emisión.";

        /// <summary>Mensaje de validación Message045.</summary>
        public const string Message045 = "Una nota debe indicar una factura electrónica o boleta electrónica válida que modifica.";

        /// <summary>Mensaje de validación Message046.</summary>
        public const string Message046 = "Elige el motivo de la nota.";

        /// <summary>Mensaje de validación Message047.</summary>
        public const string Message047 = "El sustento debe tener entre 1 y 500 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message048.</summary>
        public const string Message048 = "El motivo de la nota de crédito no es válido.";

        /// <summary>Mensaje de validación Message049.</summary>
        public const string Message049 = "El motivo de la nota de débito no es válido.";

        /// <summary>Mensaje de validación Message050.</summary>
        public const string Message050 = "El motivo 13 (penalidades) solo se admite para operaciones inafectas desde 2027.";
    }
}