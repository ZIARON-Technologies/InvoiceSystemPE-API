namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación y gestión de productos.</summary>
    public static class Product
    {
        /// <summary>No encontramos el producto.</summary>
        public const string NotFound = "No encontramos el producto.";

        /// <summary>Ya tienes un producto con ese código.</summary>
        public const string CodeExists = "Ya tienes un producto con ese código.";

        /// <summary>Ya tienes otro producto con ese código.</summary>
        public const string OtherCodeExists = "Ya tienes otro producto con ese código.";

        /// <summary>Escribe un código de hasta 30 caracteres (letras, números, guion, guion bajo o punto).</summary>
        public const string InvalidCode = "Escribe un código de hasta 30 caracteres (letras, números, guion, guion bajo o punto).";

        /// <summary>Escribe una descripción de hasta 500 caracteres.</summary>
        public const string InvalidDescription = "Escribe una descripción de hasta 500 caracteres.";

        /// <summary>El precio debe estar entre 0 y 9 999 999 999.999999.</summary>
        public const string InvalidPrice = "El precio debe estar entre 0 y 9 999 999 999.999999.";

        /// <summary>Elige una unidad de medida válida de SUNAT.</summary>
        public const string InvalidUnit = "Elige una unidad de medida válida de SUNAT.";

        /// <summary>Elige una moneda válida de SUNAT.</summary>
        public const string InvalidCurrency = "Elige una moneda válida de SUNAT.";

        /// <summary>Elige una afectación de IGV válida de SUNAT.</summary>
        public const string InvalidTaxTreatment = "Elige una afectación de IGV válida de SUNAT.";

        /// <summary>El código de producto SUNAT debe tener 8 dígitos.</summary>
        public const string InvalidSunatCode = "El código de producto SUNAT debe tener 8 dígitos.";
    }
}