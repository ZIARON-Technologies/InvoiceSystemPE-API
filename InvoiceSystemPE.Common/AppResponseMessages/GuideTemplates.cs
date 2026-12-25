namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de mensajes dinámicos de guías de remisión.</summary>
    public static class GuideTemplates
    {
        /// <summary>Mensaje PartyName.</summary>
        public const string PartyName = "Indica el nombre o la razón social {0}.";


        /// <summary>Plantilla de validación Message001.</summary>
        public const string Message001 = "Bien {0}: escribe la descripción (hasta 500 caracteres, sin saltos de línea).";

        /// <summary>Plantilla de validación Message002.</summary>
        public const string Message002 = "Bien {0}: la cantidad debe ser mayor a cero.";

        /// <summary>Plantilla de validación Message003.</summary>
        public const string Message003 = "Bien {0}: el código tiene hasta 30 caracteres.";

        /// <summary>Plantilla de validación Message004.</summary>
        public const string Message004 = "Bien {0}: la unidad de medida no es válida (por ejemplo NIU o KGM).";

        /// <summary>Plantilla de validación Message005.</summary>
        public const string Message005 = "Elige el tipo de documento {0}.";

        /// <summary>Plantilla de validación Message006.</summary>
        public const string Message006 = "El RUC {0} no es válido.";

        /// <summary>Plantilla de validación Message007.</summary>
        public const string Message007 = "El DNI {0} tiene 8 dígitos.";

        /// <summary>Plantilla de validación Message008.</summary>
        public const string Message008 = "Indica el documento {0} (hasta 15 letras o números).";

        /// <summary>Plantilla de validación Message009.</summary>
        public const string Message009 = "Elige el distrito del punto {0}.";

        /// <summary>Plantilla de validación Message010.</summary>
        public const string Message010 = "Escribe la dirección del punto {0} (de 3 a 500 caracteres).";

        /// <summary>Plantilla de validación Message011.</summary>
        public const string Message011 = "Indica el código de establecimiento SUNAT del punto {0} (4 dígitos; 0000 si es tu domicilio fiscal).";

        /// <summary>Plantilla de validación Message012.</summary>
        public const string Message012 = "Puedes relacionar hasta {0} documentos.";

        /// <summary>Plantilla de validación Message013.</summary>
        public const string Message013 = "Documento {0}: ese tipo de documento no se puede relacionar a esta guía.";

        /// <summary>Plantilla de validación Message014.</summary>
        public const string Message014 = "Documento {0}: escribe la serie y el número. Ejemplo: F001-123.";

        /// <summary>Plantilla de validación Message015.</summary>
        public const string Message015 = "Documento {0}: ya lo relacionaste.";

        /// <summary>Plantilla de validación Message016.</summary>
        public const string Message016 = "Documento {0}: indica el RUC de quien lo emitió.";
    }
}