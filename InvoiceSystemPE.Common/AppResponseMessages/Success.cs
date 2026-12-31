namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes informativos para operaciones completadas.</summary>
    public static class Success
    {
        /// <summary>Consulta completada.</summary>
        public const string Query = "Consulta realizada correctamente.";
        /// <summary>Registro creado.</summary>
        public const string Created = "Registro creado correctamente.";
        /// <summary>Registro actualizado.</summary>
        public const string Updated = "Registro actualizado correctamente.";
        /// <summary>Registro eliminado.</summary>
        public const string Deleted = "Registro eliminado correctamente.";
        /// <summary>Operación completada.</summary>
        public const string Operation = "Operación realizada correctamente.";
        /// <summary>Inicio de sesión completado.</summary>
        public const string Login = "Inicio de sesión correcto.";
        /// <summary>Cuenta registrada.</summary>
        public const string AccountRegistered = "Cuenta registrada correctamente.";
        /// <summary>Sesión renovada.</summary>
        public const string SessionRenewed = "Sesión renovada correctamente.";
        /// <summary>Comprobante reenviado.</summary>
        public const string DocumentResent = "Comprobante enviado a SUNAT correctamente.";
        /// <summary>Solicitud de anulación registrada.</summary>
        public const string CancellationRequested = "Solicitud de anulación registrada correctamente.";
    }
}