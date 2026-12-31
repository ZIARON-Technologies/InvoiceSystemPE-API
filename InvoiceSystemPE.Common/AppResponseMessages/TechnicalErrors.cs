namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes técnicos para excepciones y errores de configuración.</summary>
    public static class TechnicalErrors
    {
        /// <summary>Mensaje SignatureDigestUnavailable.</summary>
        public const string SignatureDigestUnavailable = "No se pudo calcular el resumen de la firma.";


        /// <summary>Mensaje técnico Message001.</summary>
        public const string Message001 = "Configura un código de plan y una duración válidos para el período de prueba.";

        /// <summary>Mensaje técnico Message002.</summary>
        public const string Message002 = "El plan de prueba configurado debe estar activo, ser gratuito y tener un límite de comprobantes.";

        /// <summary>Mensaje técnico Message003.</summary>
        public const string Message003 = "Email:TokenValidityMinutes debe estar entre 5 y 1440, y Email:RecoveryValidityMinutes entre 5 y 60.";

        /// <summary>Mensaje técnico Message004.</summary>
        public const string Message004 = "Email:CodeValidityMinutes debe estar entre 5 y 60 e IntentosCodigo entre 3 y 10.";

        /// <summary>Mensaje técnico Message005.</summary>
        public const string Message005 = "Email:SubmissionsPerHour debe estar entre 2 y 20.";

        /// <summary>Mensaje técnico Message006.</summary>
        public const string Message006 = "La sección Mfa contiene valores inválidos (Emisor sin ':', MinutosDesafio 1-15, IntentosDesafio 3-10, MinutosConfiguracion 5-60, CantidadCodigosRecuperacion 5-20).";

        /// <summary>Mensaje técnico Message007.</summary>
        public const string Message007 = "La sección SeguridadCuenta contiene una política de bloqueo inválida.";

        /// <summary>Mensaje técnico Message008.</summary>
        public const string Message008 = "La semilla TOTP no es válida.";

        /// <summary>Mensaje técnico Message009.</summary>
        public const string Message009 = "ShareDocuments:ApplicationUrl debe ser una URL absoluta sin barra final.";

        /// <summary>Mensaje técnico Message010.</summary>
        public const string Message010 = "ShareDocuments:DocumentPath debe empezar con / e incluir {token}.";

        /// <summary>Mensaje técnico Message011.</summary>
        public const string Message011 = "ShareDocuments:UrlWhatsApp debe ser una URL HTTPS absoluta.";

        /// <summary>Mensaje técnico Message012.</summary>
        public const string Message012 = "ShareDocuments:ValidityMinutes debe estar entre 5 minutos y 30 días.";

        /// <summary>Mensaje técnico Message013.</summary>
        public const string Message013 = "La reserva de tarjeta cambió durante el registro.";

        /// <summary>Mensaje técnico Message014.</summary>
        public const string Message014 = "La respuesta del proveedor no coincide con el cliente.";

        /// <summary>Mensaje técnico Message015.</summary>
        public const string Message015 = "El comprobante debe tener al menos un ítem.";

        /// <summary>Mensaje técnico Message016.</summary>
        public const string Message016 = "El ICBPER por bolsa no puede ser negativo.";

        /// <summary>Mensaje técnico Message017.</summary>
        public const string Message017 = "La continuación 3DS no está disponible.";

        /// <summary>Mensaje técnico Message018.</summary>
        public const string Message018 = "Email:Transport = CarpetaLocal solo se permite en Development.";

        /// <summary>Mensaje técnico Message019.</summary>
        public const string Message019 = "Configura Email:Sender y Email:SenderName para enviar correos.";

        /// <summary>Mensaje técnico Message020.</summary>
        public const string Message020 = "Email:ApplicationUrl debe ser una dirección absoluta sin barra final (por ejemplo, la del frontend).";

        /// <summary>Mensaje técnico Message021.</summary>
        public const string Message021 = "La aplicación de propuestas requiere SQL Server.";

        /// <summary>Mensaje técnico Message022.</summary>
        public const string Message022 = "La aplicación transaccional de cupones requiere SQL Server.";

        /// <summary>Mensaje técnico Message023.</summary>
        public const string Message023 = "La aplicación transaccional de cambios requiere SQL Server.";

        /// <summary>Mensaje técnico Message024.</summary>
        public const string Message024 = "La aplicación transaccional de pagos requiere SQL Server.";

        /// <summary>Mensaje técnico Message025.</summary>
        public const string Message025 = "La revisión de pagos requiere SQL Server.";

        /// <summary>Mensaje técnico Message026.</summary>
        public const string Message026 = "La autorización requiere SQL Server.";

        /// <summary>Mensaje técnico Message027.</summary>
        public const string Message027 = "La revocación requiere SQL Server.";

        /// <summary>Mensaje técnico Message028.</summary>
        public const string Message028 = "El control de emisión requiere SQL Server.";

        /// <summary>Mensaje técnico Message029.</summary>
        public const string Message029 = "El bloqueo requiere una transacción activa.";

        /// <summary>Mensaje técnico Message030.</summary>
        public const string Message030 = "La cuenta ya no existe.";

        /// <summary>Mensaje técnico Message031.</summary>
        public const string Message031 = "La liberación de cupones requiere SQL Server.";

        /// <summary>Mensaje técnico Message032.</summary>
        public const string Message032 = "La reserva de cupones requiere SQL Server.";

        /// <summary>Mensaje técnico Message033.</summary>
        public const string Message033 = "La administración de cupones requiere SQL Server.";

        /// <summary>Mensaje técnico Message034.</summary>
        public const string Message034 = "El registro de empresas requiere SQL Server.";

        /// <summary>Mensaje técnico Message035.</summary>
        public const string Message035 = "La reserva de pagos requiere SQL Server.";

        /// <summary>Mensaje técnico Message036.</summary>
        public const string Message036 = "La cuenta no está disponible para reservar el pago.";

        /// <summary>Mensaje técnico Message037.</summary>
        public const string Message037 = "La orden no pertenece a la cuenta.";

        /// <summary>Mensaje técnico Message038.</summary>
        public const string Message038 = "El intento de pago ya no existe.";

        /// <summary>Mensaje técnico Message039.</summary>
        public const string Message039 = "La continuación de pagos requiere SQL Server.";

        /// <summary>Mensaje técnico Message040.</summary>
        public const string Message040 = "El cierre de intentos requiere SQL Server.";

        /// <summary>Mensaje técnico Message041.</summary>
        public const string Message041 = "La administración de permisos requiere SQL Server.";

        /// <summary>Mensaje técnico Message042.</summary>
        public const string Message042 = "La administración de planes requiere SQL Server.";

        /// <summary>Mensaje técnico Message043.</summary>
        public const string Message043 = "La renovación gratuita requiere SQL Server.";

        /// <summary>Mensaje técnico Message044.</summary>
        public const string Message044 = "La preparación de envío requiere SQL Server.";

        /// <summary>Mensaje técnico Message045.</summary>
        public const string Message045 = "La preparación de renovación requiere SQL Server.";

        /// <summary>Mensaje técnico Message046.</summary>
        public const string Message046 = "La reserva de renovación requiere SQL Server.";

        /// <summary>Mensaje técnico Message047.</summary>
        public const string Message047 = "El registro requiere SQL Server.";

        /// <summary>Mensaje técnico Message048.</summary>
        public const string Message048 = "El cierre requiere SQL Server.";

        /// <summary>Mensaje técnico Message049.</summary>
        public const string Message049 = "El retiro requiere SQL Server.";

        /// <summary>Mensaje técnico Message050.</summary>
        public const string Message050 = "La publicación requiere SQL Server.";

        /// <summary>Mensaje técnico Message051.</summary>
        public const string Message051 = "La aceptación requiere SQL Server.";

        /// <summary>Mensaje técnico Message052.</summary>
        public const string Message052 = "La creación de órdenes requiere SQL Server.";

        /// <summary>Mensaje técnico Message053.</summary>
        public const string Message053 = "La reserva de tarjetas requiere SQL Server.";

        /// <summary>Mensaje técnico Message054.</summary>
        public const string Message054 = "La cuenta no está disponible para registrar tarjetas.";

        /// <summary>Mensaje técnico Message055.</summary>
        public const string Message055 = "La deshabilitación requiere SQL Server.";

        /// <summary>Mensaje técnico Message056.</summary>
        public const string Message056 = "La actualización de seguridad requiere SQL Server.";

        /// <summary>Mensaje técnico Message057.</summary>
        public const string Message057 = "El usuario ya no existe.";

        /// <summary>Mensaje técnico Message058.</summary>
        public const string Message058 = "La resolución de vouchers requiere SQL Server.";

        /// <summary>Mensaje técnico Message059.</summary>
        public const string Message059 = "La recepción de vouchers requiere SQL Server.";

        /// <summary>Mensaje técnico Message060.</summary>
        public const string Message060 = "La sección Observabilidad tiene valores fuera de rango (CapacidadCola 10–100000, TamanoLote 1–1000, UmbralSolicitudLentaMs 100–600000).";

        /// <summary>Mensaje técnico Message061.</summary>
        public const string Message061 = "OpenTelemetry:Endpoint debe ser una URL http(s) sin credenciales.";

        /// <summary>Mensaje técnico Message062.</summary>
        public const string Message062 = "OpenTelemetry:Protocolo debe ser grpc o http/protobuf.";

        /// <summary>Mensaje técnico Message063.</summary>
        public const string Message063 = "OpenTelemetry:FraccionMuestreo debe estar entre 0 y 1.";

        /// <summary>Mensaje técnico Message064.</summary>
        public const string Message064 = "El importe debe ser positivo y tener como máximo dos decimales.";

        /// <summary>Mensaje técnico Message065.</summary>
        public const string Message065 = "Configura una descripción válida para las órdenes de Culqi.";

        /// <summary>Mensaje técnico Message066.</summary>
        public const string Message066 = "La orden de prueba no contiene datos válidos o no está preparada para pago.";

        /// <summary>Mensaje técnico Message067.</summary>
        public const string Message067 = "El identificador de orden no es válido.";

        /// <summary>Mensaje técnico Message068.</summary>
        public const string Message068 = "El identificador del evento no es válido.";

        /// <summary>Mensaje técnico Message069.</summary>
        public const string Message069 = "Configura la ruta de eventos de Culqi.";

        /// <summary>Mensaje técnico Message070.</summary>
        public const string Message070 = "El evento consultado no contiene datos válidos.";

        /// <summary>Mensaje técnico Message071.</summary>
        public const string Message071 = "Culqi devolvió un evento inválido.";

        /// <summary>Mensaje técnico Message072.</summary>
        public const string Message072 = "Los cargos de prueba no están disponibles.";

        /// <summary>Mensaje técnico Message073.</summary>
        public const string Message073 = "Los datos del cargo de prueba no son válidos.";

        /// <summary>Mensaje técnico Message074.</summary>
        public const string Message074 = "El identificador del dispositivo no es válido.";

        /// <summary>Mensaje técnico Message075.</summary>
        public const string Message075 = "La continuación 3DS no está habilitada o su contrato no está configurado.";

        /// <summary>Mensaje técnico Message076.</summary>
        public const string Message076 = "Los datos de la autenticación 3DS no son válidos.";

        /// <summary>Mensaje técnico Message077.</summary>
        public const string Message077 = "Los cargos recurrentes de prueba no están disponibles.";

        /// <summary>Mensaje técnico Message078.</summary>
        public const string Message078 = "Los datos del cargo recurrente de prueba no son válidos.";

        /// <summary>Mensaje técnico Message079.</summary>
        public const string Message079 = "El importe está fuera de los límites documentados para un cargo.";

        /// <summary>Mensaje técnico Message080.</summary>
        public const string Message080 = "El cargo de prueba no está disponible o su identificador no es válido.";

        /// <summary>Mensaje técnico Message081.</summary>
        public const string Message081 = "El cargo consultado no coincide con el identificador solicitado.";

        /// <summary>Mensaje técnico Message082.</summary>
        public const string Message082 = "El cargo recibido no coincide con la orden o el importe solicitado.";

        /// <summary>Mensaje técnico Message083.</summary>
        public const string Message083 = "Culqi devolvió una respuesta de cargo inválida.";

        /// <summary>Mensaje técnico Message084.</summary>
        public const string Message084 = "Configura la URL HTTPS, ruta, tiempo y clave de prueba de Culqi en el proveedor seguro de configuración.";

        /// <summary>Mensaje técnico Message085.</summary>
        public const string Message085 = "La ruta del servicio Culqi no es válida.";

        /// <summary>Mensaje técnico Message086.</summary>
        public const string Message086 = "La ruta de Culqi debe pertenecer al proveedor configurado.";

        /// <summary>Mensaje técnico Message087.</summary>
        public const string Message087 = "Culqi devolvió una orden incompleta.";

        /// <summary>Mensaje técnico Message088.</summary>
        public const string Message088 = "Culqi devolvió una respuesta de orden inválida.";

        /// <summary>Mensaje técnico Message089.</summary>
        public const string Message089 = "La sesión de Izipay no está configurada.";

        /// <summary>Mensaje técnico Message090.</summary>
        public const string Message090 = "Los datos de la operación no son válidos.";

        /// <summary>Mensaje técnico Message091.</summary>
        public const string Message091 = "El importe supera el límite de la pasarela.";

        /// <summary>Mensaje técnico Message092.</summary>
        public const string Message092 = "No se pudo preparar la sesión con el proveedor.";

        /// <summary>Mensaje técnico Message093.</summary>
        public const string Message093 = "La respuesta de sesión no es válida.";

        /// <summary>Mensaje técnico Message094.</summary>
        public const string Message094 = "Los datos de contacto del cliente están incompletos.";

        /// <summary>Mensaje técnico Message095.</summary>
        public const string Message095 = "La pasarela devolvió un cliente de prueba inválido.";

        /// <summary>Mensaje técnico Message096.</summary>
        public const string Message096 = "El cliente o token temporal de prueba no son válidos.";

        /// <summary>Mensaje técnico Message097.</summary>
        public const string Message097 = "La pasarela devolvió una tarjeta de prueba incompleta o no coincidente.";

        /// <summary>Mensaje técnico Message098.</summary>
        public const string Message098 = "La referencia de tarjeta de prueba no es válida.";

        /// <summary>Mensaje técnico Message099.</summary>
        public const string Message099 = "La integración de tarjetas de prueba no está disponible.";

        /// <summary>Mensaje técnico Message100.</summary>
        public const string Message100 = "La tarjeta consultada tiene datos incompletos o no coincidentes.";

        /// <summary>Mensaje técnico Message101.</summary>
        public const string Message101 = "La ruta de la pasarela no pertenece al proveedor configurado.";

        /// <summary>Mensaje técnico Message102.</summary>
        public const string Message102 = "La respuesta de la pasarela supera el tamaño permitido.";

        /// <summary>Mensaje técnico Message103.</summary>
        public const string Message103 = "La respuesta de la pasarela no es válida.";

        /// <summary>Mensaje técnico Message104.</summary>
        public const string Message104 = "Configura KeyVault:Uri para registrar credenciales de producción.";

        /// <summary>Mensaje técnico Message105.</summary>
        public const string Message105 = "Falta la clave de firma de los tokens (Jwt:SigningKey). Configúrela en Key Vault o en variables de entorno.";

        /// <summary>Mensaje técnico Message106.</summary>
        public const string Message106 = "DataProtection:KeyVaultKeyUrl es obligatoria cuando las llaves se guardan en un blob.";

        /// <summary>Mensaje técnico Message107.</summary>
        public const string Message107 = "Configura DataProtection:KeysBlobUrl y UrlLlaveKeyVault (Azure) o DataProtection:KeyFolder: sin un lugar persistente, las llaves se pierden al reiniciar.";

        /// <summary>Mensaje técnico Message108.</summary>
        public const string Message108 = "La cuenta y la tarjeta son obligatorias.";

        /// <summary>Mensaje técnico Message109.</summary>
        public const string Message109 = "La URL del webhook no es una dirección HTTPS pública.";

        /// <summary>Mensaje técnico Message110.</summary>
        public const string Message110 = "La URL del webhook apunta a una dirección que no es pública.";

        /// <summary>Mensaje técnico Message111.</summary>
        public const string Message111 = "La respuesta de SUNAT no trae cac:DocumentResponse/cac:Response.";

        /// <summary>Mensaje técnico Message112.</summary>
        public const string Message112 = "El archivo de respuesta de SUNAT es demasiado grande.";

        /// <summary>Mensaje técnico Message113.</summary>
        public const string Message113 = "El CDR GRE no contiene XML.";

        /// <summary>Mensaje técnico Message114.</summary>
        public const string Message114 = "El ZIP de respuesta no trae el XML del CDR.";

        /// <summary>Mensaje técnico Message115.</summary>
        public const string Message115 = "El certificado digital no tiene clave privada RSA: no sirve para firmar.";

        /// <summary>Mensaje técnico Message116.</summary>
        public const string Message116 = "El XML no tiene ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent para la firma.";

        /// <summary>Mensaje técnico Message117.</summary>
        public const string Message117 = "El comprobante no tiene ítems.";

        /// <summary>Mensaje técnico Message118.</summary>
        public const string Message118 = "Una nota debe tener documento modificado, motivo y sustento.";

        /// <summary>Mensaje técnico Message119.</summary>
        public const string Message119 = "La guía debe tener al menos un bien trasladado.";

        /// <summary>Mensaje técnico Message120.</summary>
        public const string Message120 = "El resumen diario no contiene comprobantes.";

        /// <summary>Mensaje técnico Message121.</summary>
        public const string Message121 = "La comunicación de baja no contiene comprobantes.";

        /// <summary>Mensaje técnico Message122.</summary>
        public const string Message122 = "ReverseProxy:ForwardLimit debe ser 1 o más.";

        /// <summary>Mensaje técnico Message123.</summary>
        public const string Message123 = "ProxyInverso está habilitado: indica sus Proxies o Redes confiables (o ConfiarEnCualquierOrigen si la API solo se alcanza a través del proxy).";

        /// <summary>Mensaje técnico Message124.</summary>
        public const string Message124 = "La configuración RateLimit debe tener una ventana válida y límites mayores que cero.";

        /// <summary>Mensaje técnico Message125.</summary>
        public const string Message125 = "Falta la sección RateLimit de configuración.";

        /// <summary>Mensaje técnico Message126.</summary>
        public const string Message126 = "Falta la sección SeguridadCuenta de configuración.";

        /// <summary>Mensaje técnico Message127.</summary>
        public const string Message127 = "Falta la sección Mfa de configuración.";

        /// <summary>Mensaje técnico Message128.</summary>
        public const string Message128 = "Email:RequiresConfirmation requiere configurar un proveedor de correo que entregue los enlaces.";

        /// <summary>Mensaje técnico Message129.</summary>
        public const string Message129 = "Email:Transport = Azure requiere Email:Azure:Endpoint (https) o Email:Azure:ConnectionString (en User Secrets o Key Vault).";

        /// <summary>Mensaje técnico Message130.</summary>
        public const string Message130 = "Email:CompanyUrl debe ser una dirección https absoluta (por ejemplo, https://ziaron.com).";

        /// <summary>Mensaje técnico Message131.</summary>
        public const string Message131 = "No se pudo descifrar un secreto guardado: faltan las llaves de Data Protection con que se cifró (ProteccionDatos). Vuelve a registrar las credenciales de la empresa.";

        /// <summary>Mensaje técnico Message132.</summary>
        public const string Message132 = "Storage:Provider = Blob requiere Storage:AccountUrl (https) y Storage:Container.";

        /// <summary>Script de semilla que no está embebido.</summary>
        public const string Message134 = "Falta el script de semilla {0} en los recursos de InvoiceSystemPE.Infrastructure.";

        /// <summary>Mensaje técnico Message133.</summary>
        public const string Message133 = "Configura Storage:Provider = Blob (Azure) o Storage:LocalPath: fuera de Development, sin un lugar persistente, los archivos se pierden al reiniciar.";
    }
}