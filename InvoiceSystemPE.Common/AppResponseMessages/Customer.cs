namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de validación y gestión de clientes.</summary>
    public static class Customer
    {
        /// <summary>No encontramos el cliente.</summary>
        public const string NotFound = "No encontramos el cliente.";

        /// <summary>Elige el tipo de documento.</summary>
        public const string ChooseDocumentType = "Elige el tipo de documento.";

        /// <summary>Este cliente está desactivado.</summary>
        public const string Inactive = "Este cliente está desactivado.";

        /// <summary>No encontramos ese documento. Escribe el nombre del cliente.</summary>
        public const string DocumentNotFound = "No encontramos ese documento. Escribe el nombre del cliente.";

        /// <summary>Ya tienes un cliente con ese documento.</summary>
        public const string DocumentExists = "Ya tienes un cliente con ese documento.";

        /// <summary>Ya tienes otro cliente con ese documento.</summary>
        public const string OtherDocumentExists = "Ya tienes otro cliente con ese documento.";

        /// <summary>Escribe la razón social.</summary>
        public const string BusinessNameRequired = "Escribe la razón social.";

        /// <summary>Escribe el nombre completo.</summary>
        public const string FullNameRequired = "Escribe el nombre completo.";

        /// <summary>Máximo 200 caracteres.</summary>
        public const string Maximum200Characters = "Máximo 200 caracteres.";

        /// <summary>Máximo 250 caracteres.</summary>
        public const string Maximum250Characters = "Máximo 250 caracteres.";

        /// <summary>Escribe un correo válido. Ejemplo: compras@cliente.pe</summary>
        public const string InvalidEmail = "Escribe un correo válido. Ejemplo: compras@cliente.pe";

        /// <summary>Escribe solo números (puede empezar con +).</summary>
        public const string InvalidPhone = "Escribe solo números (puede empezar con +).";
    }
}