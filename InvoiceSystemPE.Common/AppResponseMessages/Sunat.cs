namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes del envío y las respuestas de SUNAT.</summary>
    public static class Sunat
    {
        /// <summary>Mensaje Message035.</summary>
        public const string Message035 = "No pudimos comunicarnos con SUNAT. Reintentaremos el lote.";

        /// <summary>Mensaje Message036.</summary>
        public const string Message036 = "No pudimos consultar el ticket de SUNAT. Reintentaremos.";

        /// <summary>Mensaje Message037.</summary>
        public const string Message037 = "No pudimos consultar la constancia del comprobante ya registrado. Reintentaremos.";

        /// <summary>Mensaje Message038.</summary>
        public const string Message038 = "Falta configurar el servicio GRE de SUNAT.";

        /// <summary>Mensaje Message039.</summary>
        public const string Message039 = "El identificador de la GRE no tiene el formato exigido por SUNAT.";

        /// <summary>Mensaje Message040.</summary>
        public const string Message040 = "No fue posible comunicarse con SUNAT para enviar la GRE.";

        /// <summary>Mensaje Message041.</summary>
        public const string Message041 = "Falta configurar la consulta CDR GRE de SUNAT.";

        /// <summary>Mensaje Message042.</summary>
        public const string Message042 = "El usuario SOL no existe en SUNAT. Revisa el usuario SOL de la empresa.";

        /// <summary>Mensaje Message043.</summary>
        public const string Message043 = "SUNAT ya tiene este comprobante registrado como anulado o rechazado.";


        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "La empresa envía por OSE, pero no tiene configurada la dirección del servicio de la OSE.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "No pudimos comunicarnos con SUNAT. El comprobante quedó guardado y lo enviaremos de nuevo automáticamente.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "La empresa no tiene configurada la dirección SUNAT u OSE.";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "SUNAT respondió sin ticket. Reintentaremos el lote.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "SUNAT recibió el lote; estamos consultando su resultado.";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "SUNAT aún está procesando el lote.";

        /// <summary>Mensaje Message007.</summary>
        public const string Message007 = "SUNAT reportó errores al procesar el lote.";

        /// <summary>Mensaje Message008.</summary>
        public const string Message008 = "SUNAT indicó que el comprobante ya existe; en beta se volverá a consultar automáticamente.";

        /// <summary>Mensaje Message009.</summary>
        public const string Message009 = "No se puede consultar el CDR porque el nombre del comprobante no es válido.";

        /// <summary>Mensaje Message010.</summary>
        public const string Message010 = "SUNAT respondió sin constancia de recepción. Lo volveremos a enviar automáticamente.";

        /// <summary>Mensaje Message011.</summary>
        public const string Message011 = "applicationResponse vacío";

        /// <summary>Mensaje Message012.</summary>
        public const string Message012 = "No se pudo leer la constancia de SUNAT. Lo volveremos a enviar automáticamente.";

        /// <summary>Mensaje Message013.</summary>
        public const string Message013 = "SUNAT no autorizó las credenciales de la aplicación GRE.";

        /// <summary>Mensaje Message014.</summary>
        public const string Message014 = "SUNAT recibió la GRE sin ticket; se reintentará la consulta.";

        /// <summary>Mensaje Message015.</summary>
        public const string Message015 = "SUNAT recibió la GRE y está generando su constancia.";

        /// <summary>Mensaje Message016.</summary>
        public const string Message016 = "SUNAT no autorizó las credenciales GRE configuradas.";

        /// <summary>Mensaje Message017.</summary>
        public const string Message017 = "SUNAT continúa procesando la GRE.";

        /// <summary>Mensaje Message018.</summary>
        public const string Message018 = "No fue posible consultar el CDR de la GRE; se reintentará automáticamente.";

        /// <summary>Mensaje Message019.</summary>
        public const string Message019 = "SUNAT devolvió un CDR que no se pudo interpretar; se reintentará automáticamente.";

        /// <summary>Mensaje Message020.</summary>
        public const string Message020 = "SUNAT no está respondiendo en este momento. Lo volveremos a enviar automáticamente.";

        /// <summary>Mensaje Message021.</summary>
        public const string Message021 = "SUNAT no aceptó el usuario SOL. Revisa el usuario y la clave SOL de la empresa.";

        /// <summary>Mensaje Message022.</summary>
        public const string Message022 = "El usuario o la clave SOL no son correctos. Revísalos en la configuración de la empresa.";

        /// <summary>Mensaje Message023.</summary>
        public const string Message023 = "La clave SOL no es correcta. Actualízala en la configuración de la empresa.";

        /// <summary>Mensaje Message024.</summary>
        public const string Message024 = "El usuario SOL está desactivado en SUNAT. Actívalo desde SUNAT Operaciones en Línea.";

        /// <summary>Mensaje Message025.</summary>
        public const string Message025 = "El usuario SOL no es válido para enviar comprobantes. Revisa el usuario SOL de la empresa.";

        /// <summary>Mensaje Message026.</summary>
        public const string Message026 = "El servicio de autenticación de SUNAT no está disponible. Lo volveremos a enviar automáticamente.";

        /// <summary>Mensaje Message027.</summary>
        public const string Message027 = "El usuario SOL no tiene el perfil de emisor electrónico. Dale ese perfil desde SUNAT Operaciones en Línea.";

        /// <summary>Mensaje Message028.</summary>
        public const string Message028 = "Para enviar comprobantes se necesita un usuario SOL secundario. Créalo en SUNAT Operaciones en Línea.";

        /// <summary>Mensaje Message029.</summary>
        public const string Message029 = "La empresa no está afiliada a la facturación electrónica en SUNAT.";

        /// <summary>Mensaje Message030.</summary>
        public const string Message030 = "SUNAT está procesando un comprobante igual. Lo volveremos a consultar automáticamente.";

        /// <summary>Mensaje Message031.</summary>
        public const string Message031 = "El usuario SOL no pertenece al RUC de la empresa, o el proveedor no está autorizado a enviar por ella.";

        /// <summary>Mensaje Message032.</summary>
        public const string Message032 = "SUNAT ya tiene registrado este comprobante (probablemente de un envío anterior). Hay que consultar su constancia.";

        /// <summary>Mensaje Message033.</summary>
        public const string Message033 = "El RUC del cliente no existe en SUNAT. Revisa el número de RUC.";

        /// <summary>Mensaje Message034.</summary>
        public const string Message034 = "El tipo de documento del cliente no está permitido para este comprobante. En una factura, el cliente debe tener RUC.";
    }
}