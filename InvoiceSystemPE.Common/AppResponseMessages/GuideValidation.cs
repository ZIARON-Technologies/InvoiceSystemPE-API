namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación de guías de remisión.</summary>
    public static class GuideValidation
    {
        /// <summary>Mensaje MotiveDescription.</summary>
        public const string MotiveDescription = "Describe el motivo del traslado (hasta 100 caracteres).";

        /// <summary>Mensaje CarrierName.</summary>
        public const string CarrierName = "Indica la razón social del transportista.";

        /// <summary>Mensaje DriverFirstNames.</summary>
        public const string DriverFirstNames = "Indica los nombres del conductor.";

        /// <summary>Mensaje DriverLastNames.</summary>
        public const string DriverLastNames = "Indica los apellidos del conductor.";


        /// <summary>Mensaje de validación Message001.</summary>
        public const string Message001 = "El traslado no puede empezar antes de hoy.";

        /// <summary>Mensaje de validación Message002.</summary>
        public const string Message002 = "Elige el motivo del traslado.";

        /// <summary>Mensaje de validación Message003.</summary>
        public const string Message003 = "Las guías de importación, exportación o mercancía extranjera todavía no están disponibles. Elige otro motivo.";

        /// <summary>Mensaje de validación Message004.</summary>
        public const string Message004 = "Elige si el transporte es público o privado.";

        /// <summary>Mensaje de validación Message005.</summary>
        public const string Message005 = "Las observaciones tienen hasta 250 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message006.</summary>
        public const string Message006 = "El proveedor no puede ser tu propia empresa.";

        /// <summary>Mensaje de validación Message007.</summary>
        public const string Message007 = "Indica si el flete lo paga el remitente o un tercero.";

        /// <summary>Mensaje de validación Message008.</summary>
        public const string Message008 = "Indica un RUC válido del transportista.";

        /// <summary>Mensaje de validación Message009.</summary>
        public const string Message009 = "Si tu empresa hace el traslado, elige transporte privado.";

        /// <summary>Mensaje de validación Message010.</summary>
        public const string Message010 = "Indica la placa del vehículo (6 a 8 letras o números). Ejemplo: ABC123.";

        /// <summary>Mensaje de validación Message011.</summary>
        public const string Message011 = "Elige el tipo de documento del conductor.";

        /// <summary>Mensaje de validación Message012.</summary>
        public const string Message012 = "El DNI del conductor tiene 8 dígitos.";

        /// <summary>Mensaje de validación Message013.</summary>
        public const string Message013 = "Indica el documento del conductor (hasta 15 letras o números).";

        /// <summary>Mensaje de validación Message014.</summary>
        public const string Message014 = "Indica la licencia de conducir (9 o 10 letras o números). Ejemplo: Q12345678.";

        /// <summary>Mensaje de validación Message015.</summary>
        public const string Message015 = "Agrega al menos un bien trasladado.";

        /// <summary>Mensaje de validación Message016.</summary>
        public const string Message016 = "La guía admite hasta 9999 bienes.";

        /// <summary>Mensaje de validación Message017.</summary>
        public const string Message017 = "Indica el peso bruto total de la carga (hasta 3 decimales).";

        /// <summary>Mensaje de validación Message018.</summary>
        public const string Message018 = "El peso bruto va en kilogramos (KGM) o toneladas (TNE).";

        /// <summary>Mensaje de validación Message019.</summary>
        public const string Message019 = "El registro MTC tiene hasta 20 letras o números.";
    }
}