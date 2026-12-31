namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de errores técnicos con datos variables.</summary>
    public static class TechnicalTemplates
    {
        /// <summary>Plantilla técnica Message001.</summary>
        public const string Message001 = "Ítem {0}: la cantidad debe ser mayor a cero.";

        /// <summary>Plantilla técnica Message002.</summary>
        public const string Message002 = "Ítem {0}: el precio unitario debe ser mayor a cero.";

        /// <summary>Plantilla técnica Message003.</summary>
        public const string Message003 = "Ítem {0}: una operación gratuita no lleva descuento.";

        /// <summary>Plantilla técnica Message004.</summary>
        public const string Message004 = "Ítem {0}: el tipo de afectación del IGV '{1}' no está soportado.";

        /// <summary>Plantilla técnica Message005.</summary>
        public const string Message005 = "{0} debe ser un porcentaje entre 0 y menos de 100.";

        /// <summary>Plantilla técnica Message006.</summary>
        public const string Message006 = "Moneda no soportada: '{0}'.";

        /// <summary>Plantilla técnica Message007.</summary>
        public const string Message007 = "No hay plantilla para {0}.";

        /// <summary>Plantilla técnica Message008.</summary>
        public const string Message008 = "No se encontró la plantilla de correo {0}.";

        /// <summary>Plantilla técnica Message009.</summary>
        public const string Message009 = "No existe la serie {0}.";

        /// <summary>Plantilla técnica Message010.</summary>
        public const string Message010 = "Culqi respondió HTTP {0}.";

        /// <summary>Plantilla técnica Message011.</summary>
        public const string Message011 = "La pasarela respondió HTTP {0}.";

        /// <summary>Plantilla técnica Message012.</summary>
        public const string Message012 = "El certificado de '{0}' no trae la clave privada.";

        /// <summary>Plantilla técnica Message013.</summary>
        public const string Message013 = "No se pudo leer el certificado de '{0}': revisa que sea un .pfx en Base64 y su contraseña.";

        /// <summary>Plantilla técnica Message014.</summary>
        public const string Message014 = "La clave Jwt:SigningKey debe tener al menos {0} caracteres.";

        /// <summary>Plantilla técnica Message015.</summary>
        public const string Message015 = "Ruta de archivo no permitida: '{0}'.";

        /// <summary>Plantilla técnica Message016.</summary>
        public const string Message016 = "El código de respuesta del CDR no es numérico: '{0}'.";

        /// <summary>Plantilla técnica Message017.</summary>
        public const string Message017 = "No se encontró el recurso incrustado '{0}'.";

        /// <summary>Plantilla técnica Message018.</summary>
        public const string Message018 = "Algoritmo de firma no soportado: '{0}'. Use SHA1 o SHA256.";

        /// <summary>Plantilla técnica Message019.</summary>
        public const string Message019 = "Este generador no admite el tipo '{0}'.";

        /// <summary>Plantilla técnica Message020.</summary>
        public const string Message020 = "Ítem {0}: el descuento debe ser menor que el importe del ítem.";
    }
}