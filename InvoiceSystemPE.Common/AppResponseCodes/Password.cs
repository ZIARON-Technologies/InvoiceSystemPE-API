namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Códigos de la categoría Password.</summary>
        public static class Password
        {
            /// <summary>Código del mínimo de caracteres de la contraseña.</summary>
            public const string MinimumLength = "Password.MinimumLength";

            /// <summary>Código del máximo de caracteres de la contraseña.</summary>
            public const string MaximumLength = "Password.MaximumLength";

            /// <summary>Código del mensaje RequiresLettersAndNumbers.</summary>
            public const string RequiresLettersAndNumbers = "Password.RequiresLettersAndNumbers";
        }
    }
}