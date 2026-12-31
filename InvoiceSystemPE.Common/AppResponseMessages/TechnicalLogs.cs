namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Plantillas de registro técnico; conservar los nombres de las propiedades estructuradas.</summary>
    public static class TechnicalLogs
    {
        /// <summary>Plantilla de registro Message001.</summary>
        public const string Message001 = "Usuario {UserId} registrado";

        /// <summary>Plantilla de registro Message002.</summary>
        public const string Message002 = "Usuario {UserId} alcanzó el límite de correos por hora";

        /// <summary>Plantilla de registro Message003.</summary>
        public const string Message003 = "Usuario {UserId} bloqueado por intentos fallidos";

        /// <summary>Plantilla de registro Message004.</summary>
        public const string Message004 = "Usuario {UserId} inició sesión con un código de recuperación";

        /// <summary>Plantilla de registro Message005.</summary>
        public const string Message005 = "Se reutilizó un token de refresco revocado del usuario {UserId}: se cierran todas sus sesiones";

        /// <summary>Plantilla de registro Message006.</summary>
        public const string Message006 = "No se pudo enviar el aviso de seguridad {Type} del usuario {UserId}";

        /// <summary>Plantilla de registro Message007.</summary>
        public const string Message007 = "Usuario {UserId} activó la verificación en dos pasos";

        /// <summary>Plantilla de registro Message008.</summary>
        public const string Message008 = "Usuario {UserId} generó nuevos códigos de recuperación";

        /// <summary>Plantilla de registro Message009.</summary>
        public const string Message009 = "Usuario {UserId} desactivó la verificación en dos pasos";

        /// <summary>Plantilla de registro Message010.</summary>
        public const string Message010 = "No se pudo guardar el XML de {File}; se generará de nuevo al enviarlo.";

        /// <summary>Plantilla de registro Message011.</summary>
        public const string Message011 = "El comprobante {Document} ya lo está enviando otro proceso.";

        /// <summary>Plantilla de registro Message012.</summary>
        public const string Message012 = "No se pudo guardar el CDR de {File}.";

        /// <summary>Plantilla de registro Message013.</summary>
        public const string Message013 = "Comprobante {File}: {Result} {Code} en {Duration} ms.";

        /// <summary>Plantilla de registro Message014.</summary>
        public const string Message014 = "No se encontró el XML de {File}; se vuelve a generar.";

        /// <summary>Plantilla de registro Message015.</summary>
        public const string Message015 = "No se pudo guardar la respuesta de SUNAT del comprobante {Document}: otro proceso lo modificó.";

        /// <summary>Plantilla de registro Message016.</summary>
        public const string Message016 = "Lote de empresa {Company} sin credenciales SUNAT.";

        /// <summary>Plantilla de registro Message017.</summary>
        public const string Message017 = "No se pudo enviar la alerta de certificado de la empresa {CompanyId}";

        /// <summary>Plantilla de registro Message018.</summary>
        public const string Message018 = "Falló entrega webhook {Delivery}.";

        /// <summary>Plantilla de registro Message019.</summary>
        public const string Message019 = "La consulta de documentos respondió HTTP {Status}.";

        /// <summary>Plantilla de registro Message020.</summary>
        public const string Message020 = "No se pudo consultar el documento en el servicio externo.";

        /// <summary>Plantilla de registro Message021.</summary>
        public const string Message021 = "Correo de desarrollo ({Template}) guardado en {Folder}";

        /// <summary>Plantilla de registro Message022.</summary>
        public const string Message022 = "No se entregó un correo ({Template}) porque no hay proveedor configurado.";

        /// <summary>Plantilla de registro Message024.</summary>
        public const string Message024 = "No se pudieron guardar {Quantity} evento(s) técnico(s) ({Type}); se descartan.";

        /// <summary>Plantilla de registro Message025.</summary>
        public const string Message025 = "No se configuraron las credenciales SUNAT beta en el proveedor seguro de configuración.";

        /// <summary>Plantilla de registro Message026.</summary>
        public const string Message026 = "La empresa {CompanyId} no tiene un certificado RSA vigente para firmar.";

        /// <summary>Plantilla de registro Message027.</summary>
        public const string Message027 = "Se usa un certificado autofirmado para firmar en beta los comprobantes del RUC {Ruc}.";

        /// <summary>Plantilla de registro Message028.</summary>
        public const string Message028 = "No se envió el código de verificación ({Channel}) porque no hay proveedor configurado.";

        /// <summary>Plantilla de registro Message029.</summary>
        public const string Message029 = "SUNAT respondió HTTP {Status} a {Operation}.";

        /// <summary>Plantilla de registro Message030.</summary>
        public const string Message030 = "SUNAT respondió a {Operation} con la falla {Code}: {Message}";

        /// <summary>Plantilla de registro Message031.</summary>
        public const string Message031 = "SUNAT no respondió a {Operation} en {Seconds} s.";

        /// <summary>Plantilla de registro Message032.</summary>
        public const string Message032 = "No se pudo conectar con SUNAT para {Operation}.";

        /// <summary>Plantilla de registro Message033.</summary>
        public const string Message033 = "No se pudo leer el CDR de {File}.";

        /// <summary>Plantilla de registro Message034.</summary>
        public const string Message034 = "La base de datos no está al día. Migraciones pendientes: {Migrations}. Ejecuta: dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI";

        /// <summary>Plantilla de registro Message035.</summary>
        public const string Message035 = "No se pudo revisar si la base de datos tiene las migraciones al día.";

        /// <summary>Plantilla de registro Message037.</summary>
        public const string Message037 = "Error no controlado {Type} en solicitud {Method}. Seguimiento: {TraceId}";

        /// <summary>Plantilla de registro Message038.</summary>
        public const string Message038 = "No se pudo auditar un acceso denegado ({Type}). Seguimiento: {TraceId}";

        /// <summary>Plantilla de registro Message039.</summary>
        public const string Message039 = "Jwt:SigningKey no está configurada: se usa una clave temporal. Las sesiones se cierran al reiniciar la API (ver README).";

        /// <summary>Plantilla de registro Message040.</summary>
        public const string Message040 = "AlertasCorreoJob: {Quantity} alerta(s) enviada(s).";

        /// <summary>Plantilla de registro Message041.</summary>
        public const string Message041 = "AlertasCorreoJob: error al revisar las alertas.";

        /// <summary>Plantilla de registro Message042.</summary>
        public const string Message042 = "GuiasRemisionJob: error al procesar GRE pendientes.";

        /// <summary>Plantilla de registro Message043.</summary>
        public const string Message043 = "La configuración del proceso de renovación de prueba no es válida.";

        /// <summary>Plantilla de registro Message044.</summary>
        public const string Message044 = "Renovaciones de prueba: {Evaluated} evaluadas, {Verified} verificadas, {Pending} pendientes y {Errors} errores.";

        /// <summary>Plantilla de registro Message045.</summary>
        public const string Message045 = "No se pudo completar el recorrido de renovaciones de prueba.";

        /// <summary>Plantilla de registro Message046.</summary>
        public const string Message046 = "SunatDispatchJob iniciado (cada {Interval}).";

        /// <summary>Plantilla de registro Message047.</summary>
        public const string Message047 = "SunatDispatchJob: error al procesar los envíos pendientes.";

        /// <summary>Plantilla de registro Message048.</summary>
        public const string Message048 = "SunatDispatchJob: {Quantity} comprobante(s) por enviar.";

        /// <summary>Plantilla de registro Message049.</summary>
        public const string Message049 = "SunatDispatchJob: no se pudo enviar el comprobante {Document}.";

        /// <summary>Plantilla de registro Message050.</summary>
        public const string Message050 = "WebhooksJob: error al procesar entregas.";

        /// <summary>Plantilla de registro Message051.</summary>
        public const string Message051 = "No se pudo enviar el aviso de renovación de la cuenta {AccountId}";

        /// <summary>Plantilla de registro Message052.</summary>
        public const string Message052 = "ReservasCuponJob: {Quantity} reserva(s) de cupón vencida(s) liberada(s).";

        /// <summary>Plantilla de registro Message053.</summary>
        public const string Message053 = "ReservasCuponJob: error al liberar las reservas vencidas.";

        /// <summary>Plantilla de registro Message054.</summary>
        public const string Message054 = "Correo {Template} aceptado por Azure Communication Services (operación {Operation}).";

        /// <summary>Plantilla de registro Message055.</summary>
        public const string Message055 = "No se pudo enviar el código para confirmar el correo del usuario {UserId}; podrá pedir otro.";

        /// <summary>Plantilla de registro Message057.</summary>
        public const string Message057 = "No se pudo enviar la invitación al usuario {UserId}; puede usar «¿Olvidaste tu contraseña?» para entrar.";

        /// <summary>Plantilla de registro Message058.</summary>
        public const string Message058 = "La dependencia {Dependency} no respondió a la verificación de preparación.";

        /// <summary>Plantilla de registro Message059.</summary>
        public const string Message059 = "El servicio externo {Service} respondió con el código HTTP {Status}.";

        /// <summary>Plantilla de registro Message060.</summary>
        public const string Message060 = "El servicio externo {Service} no respondió (error de conexión o tiempo agotado).";

        /// <summary>Plantilla de registro Message062.</summary>
        public const string Message062 = "No se pudieron leer los textos traducidos: la respuesta sale en el idioma por defecto.";
    }
}