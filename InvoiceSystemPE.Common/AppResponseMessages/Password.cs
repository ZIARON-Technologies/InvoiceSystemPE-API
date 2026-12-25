namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes relacionados con contraseñas.</summary>
    public static class Password
    {
        /// <summary>La contraseña necesita letras y números.</summary>
        public const string RequiresLettersAndNumbers = "La contraseña debe tener al menos una letra y un número.";

        /// <summary>Indica la longitud mínima de la contraseña.</summary>
        public static string MinimumLength(int minimum)
        {
            return $"La contraseña debe tener al menos {minimum} caracteres.";
        }

        /// <summary>Indica la longitud máxima de la contraseña.</summary>
        public static string MaximumLength(int maximum)
        {
            return $"La contraseña no puede tener más de {maximum} caracteres.";
        }
    }
}