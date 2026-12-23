namespace InvoiceSystemPE.Common;

/// <summary>Mensajes comunes de respuesta utilizados por la aplicación y la API.</summary>
public static class AppResponseMessages
{
    /// <summary>Leyendas informativas impresas en los documentos.</summary>
    public static class DocumentNotices
    {
        /// <summary>Plantilla PrintedDocument para la representación impresa.</summary>
        public const string PrintedDocument = "Representación impresa de la {0}";

        /// <summary>Plantilla Observations para la representación impresa.</summary>
        public const string Observations = "Observaciones: {0}";

        /// <summary>Plantilla Hash para la representación impresa.</summary>
        public const string Hash = "Hash: {0}";

        /// <summary>Plantilla AdvanceDeducted para la representación impresa.</summary>
        public const string AdvanceDeducted = "Anticipo deducido: {0} del {1} por {2} {3:0.00}";

        /// <summary>Plantilla ExchangeRate para la representación impresa.</summary>
        public const string ExchangeRate = "Tipo de cambio: {0}";

        /// <summary>Plantilla DetractionDetails para la representación impresa.</summary>
        public const string DetractionDetails = "Bien o servicio: {0} · {1:0.##} % · Detracción S/ {2:0.00} · Cuenta Banco de la Nación {3}";

        /// <summary>Plantilla PerceptionDetails para la representación impresa.</summary>
        public const string PerceptionDetails = "Percepción {0:0.##} %: S/ {1:0.00} · Total a cobrar con percepción: S/ {2:0.00}";

        /// <summary>Plantilla RetentionDetails para la representación impresa.</summary>
        public const string RetentionDetails = "Retención del IGV {0:0.##} %: {1} {2:0.00} (base {1} {3:0.00})";

        /// <summary>Leyenda AdvanceReceipt.</summary>
        public const string AdvanceReceipt = "Comprobante por anticipo recibido.";

        /// <summary>Leyenda ExportExempt.</summary>
        public const string ExportExempt = "Exportación: operación no gravada con el IGV.";

        /// <summary>Leyenda DetractionNotice.</summary>
        public const string DetractionNotice = "Operación sujeta al Sistema de Pago de Obligaciones Tributarias (SPOT).";

        /// <summary>Leyenda PerceptionNotice.</summary>
        public const string PerceptionNotice = "Comprobante de percepción.";

        /// <summary>Leyenda GuideQrPending.</summary>
        public const string GuideQrPending = "El QR de consulta de SUNAT aparece cuando la guía es aceptada.";

    }

    /// <summary>Etiquetas de las representaciones impresas.</summary>
    public static class DocumentLabels
    {
        /// <summary>Etiqueta Description.</summary>
        public const string Description = "Descripción";

        /// <summary>Etiqueta QuantityShort.</summary>
        public const string QuantityShort = "Cant.";

        /// <summary>Etiqueta Total.</summary>
        public const string Total = "Total";

        /// <summary>Etiqueta Invoice.</summary>
        public const string Invoice = "Factura electrónica";

        /// <summary>Etiqueta Receipt.</summary>
        public const string Receipt = "Boleta electrónica";

        /// <summary>Etiqueta CreditNote.</summary>
        public const string CreditNote = "Nota de crédito electrónica";

        /// <summary>Etiqueta DebitNote.</summary>
        public const string DebitNote = "Nota de débito electrónica";

        /// <summary>Etiqueta ElectronicDocument.</summary>
        public const string ElectronicDocument = "Comprobante electrónico";

        /// <summary>Etiqueta TransferDetails.</summary>
        public const string TransferDetails = "Datos del traslado";

        /// <summary>Etiqueta IssueDate.</summary>
        public const string IssueDate = "Fecha de emisión";

        /// <summary>Etiqueta CarrierDelivery.</summary>
        public const string CarrierDelivery = "Entrega al transportista";

        /// <summary>Etiqueta TransferStart.</summary>
        public const string TransferStart = "Inicio del traslado";

        /// <summary>Etiqueta Reason.</summary>
        public const string Reason = "Motivo";

        /// <summary>Etiqueta TransportMode.</summary>
        public const string TransportMode = "Modalidad";

        /// <summary>Sufijo para vehículos M1 o L.</summary>
        public const string SmallVehicleSuffix = " (vehículo M1 o L)";

        /// <summary>Etiqueta PublicTransport.</summary>
        public const string PublicTransport = "Transporte público";

        /// <summary>Etiqueta PrivateTransport.</summary>
        public const string PrivateTransport = "Transporte privado";

        /// <summary>Etiqueta FreightPayer.</summary>
        public const string FreightPayer = "Paga el flete";

        /// <summary>Etiqueta GrossWeight.</summary>
        public const string GrossWeight = "Peso bruto";

        /// <summary>Etiqueta Parties.</summary>
        public const string Parties = "Partes";

        /// <summary>Etiqueta Sender.</summary>
        public const string Sender = "Remitente";

        /// <summary>Etiqueta Recipient.</summary>
        public const string Recipient = "Destinatario";

        /// <summary>Etiqueta Supplier.</summary>
        public const string Supplier = "Proveedor";

        /// <summary>Etiqueta Buyer.</summary>
        public const string Buyer = "Comprador";

        /// <summary>Etiqueta Route.</summary>
        public const string Route = "Recorrido";

        /// <summary>Etiqueta Origin.</summary>
        public const string Origin = "Partida";

        /// <summary>Etiqueta Destination.</summary>
        public const string Destination = "Llegada";

        /// <summary>Etiqueta Transport.</summary>
        public const string Transport = "Transporte";

        /// <summary>Etiqueta Carrier.</summary>
        public const string Carrier = "Transportista";

        /// <summary>Etiqueta MtcRegistration.</summary>
        public const string MtcRegistration = "Registro MTC";

        /// <summary>Etiqueta Vehicle.</summary>
        public const string Vehicle = "Vehículo";

        /// <summary>Etiqueta Driver.</summary>
        public const string Driver = "Conductor";

        /// <summary>Etiqueta RelatedDocuments.</summary>
        public const string RelatedDocuments = "Documentos relacionados";

        /// <summary>Etiqueta ItemNumber.</summary>
        public const string ItemNumber = "N°";

        /// <summary>Etiqueta Code.</summary>
        public const string Code = "Código";

        /// <summary>Etiqueta Goods.</summary>
        public const string Goods = "Bien trasladado";

        /// <summary>Etiqueta Quantity.</summary>
        public const string Quantity = "Cantidad";

        /// <summary>Etiqueta UnitShort.</summary>
        public const string UnitShort = "Und.";

        /// <summary>Etiqueta GuideRepresentation.</summary>
        public const string GuideRepresentation = "Representación impresa de la Guía de Remisión Electrónica";

        /// <summary>Etiqueta SenderGuide.</summary>
        public const string SenderGuide = "GUÍA DE REMISIÓN ELECTRÓNICA REMITENTE";

        /// <summary>Etiqueta CarrierGuide.</summary>
        public const string CarrierGuide = "GUÍA DE REMISIÓN ELECTRÓNICA TRANSPORTISTA";

        /// <summary>Etiqueta Pending.</summary>
        public const string Pending = "Pendiente";

    }

    /// <summary>Textos compartidos de las plantillas de correo.</summary>
    public static class EmailBody
    {
        /// <summary>Texto VoucherSubject del correo.</summary>
        public const string VoucherSubject = "{0} {1} de {2}";

        /// <summary>Texto BrowserFallback del correo.</summary>
        public const string BrowserFallback = "Navegador";

        /// <summary>Texto BrowserWithSystem del correo.</summary>
        public const string BrowserWithSystem = "{0} en {1}";

        /// <summary>Texto AlertGreeting del correo.</summary>
        public const string AlertGreeting = "Hola, {{nombre}}. {{mensaje}}";

        /// <summary>Texto SecurityGreeting del correo.</summary>
        public const string SecurityGreeting = "Hola, {{nombre}}. {{descripcion}}";

        /// <summary>Texto IssueDateLabel del correo.</summary>
        public const string IssueDateLabel = "Fecha de emisión";

        /// <summary>Texto DateLabel del correo.</summary>
        public const string DateLabel = "Fecha";

        /// <summary>Texto OriginLabel del correo.</summary>
        public const string OriginLabel = "Desde";

        /// <summary>Texto PeruTime del correo.</summary>
        public const string PeruTime = "hora de Perú";

        /// <summary>Texto IssuerLabel del correo.</summary>
        public const string IssuerLabel = "Emisor";

        /// <summary>Texto VoucherLabel del correo.</summary>
        public const string VoucherLabel = "Comprobante";

        /// <summary>Texto TotalLabel del correo.</summary>
        public const string TotalLabel = "Total";

        /// <summary>Texto SecurityAdviceHtml del correo.</summary>
        public const string SecurityAdviceHtml = "Si fuiste tú, no tienes que hacer nada. Si no reconoces este cambio, cambia tu contraseña y revisa la seguridad de tu cuenta cuanto antes.";

        /// <summary>Texto SecurityAdviceText del correo.</summary>
        public const string SecurityAdviceText = "Si fuiste tú, no tienes que hacer nada. Si no reconoces este cambio, cambia tu contraseña y revisa la seguridad de tu cuenta cuanto antes:";

        /// <summary>Texto SecurityButton del correo.</summary>
        public const string SecurityButton = "Revisar mi seguridad";

        /// <summary>Texto VoucherIntro del correo.</summary>
        public const string VoucherIntro = "Hola, {{nombre}}. {{emisor}} te envía su {{tipoMinuscula}}. Adjuntamos el PDF (representación impresa) y el XML (el comprobante electrónico con validez legal).";

        /// <summary>Texto VoucherAdvice del correo.</summary>
        public const string VoucherAdvice = "Puedes verificar el comprobante en la consulta de comprobantes electrónicos de SUNAT. Si tienes dudas sobre la compra, comunícate con {{emisor}}.";

        /// <summary>Texto AutomatedNotice del correo.</summary>
        public const string AutomatedNotice = "Este es un mensaje automático de {{marca}}; por favor, no lo respondas.";

        /// <summary>Texto ProductNotice del correo.</summary>
        public const string ProductNotice = "{{marca}} es un producto de {{empresa}}.";

        /// <summary>Texto BrandTagline del correo.</summary>
        public const string BrandTagline = "· Facturación electrónica";

        /// <summary>Texto ConfirmationIntro del correo.</summary>
        public const string ConfirmationIntro = "Hola, {{nombre}}. Confirma que este correo es tuyo: así podrás recuperar tu cuenta si olvidas tu contraseña y recibirás los avisos de seguridad.";

        /// <summary>Texto ConfirmationButton del correo.</summary>
        public const string ConfirmationButton = "Confirmar mi correo";

        /// <summary>Texto LinkExpiryHtml del correo.</summary>
        public const string LinkExpiryHtml = "El enlace vence en {{minutos}} minutos y sirve una sola vez. Si el botón no abre, copia esta dirección en tu navegador:";

        /// <summary>Texto ConfirmationLinkText del correo.</summary>
        public const string ConfirmationLinkText = "Abre este enlace para confirmarlo (vence en {{minutos}} minutos y sirve una sola vez):";

        /// <summary>Texto ConfirmationSafety del correo.</summary>
        public const string ConfirmationSafety = "Si no creaste una cuenta en {{marca}}, ignora este correo.";

        /// <summary>Texto RecoveryIntroHtml del correo.</summary>
        public const string RecoveryIntroHtml = "Hola, {{nombre}}. Recibimos un pedido para recuperar el acceso a tu cuenta. Pulsa el botón para crear una contraseña nueva.";

        /// <summary>Texto RecoveryIntroText del correo.</summary>
        public const string RecoveryIntroText = "Hola, {{nombre}}. Recibimos un pedido para recuperar el acceso a tu cuenta.";

        /// <summary>Texto RecoveryButton del correo.</summary>
        public const string RecoveryButton = "Crear contraseña nueva";

        /// <summary>Texto RecoveryLinkText del correo.</summary>
        public const string RecoveryLinkText = "Abre este enlace para crear una contraseña nueva (vence en {{minutos}} minutos y sirve una sola vez):";

        /// <summary>Texto RecoverySafety del correo.</summary>
        public const string RecoverySafety = "Si no lo pediste, ignora este correo: tu contraseña no cambia.";

        /// <summary>Texto VerificationIntro del correo.</summary>
        public const string VerificationIntro = "Hola, {{nombre}}. Escribe este código en {{marca}} para {{proposito}}:";

        /// <summary>Texto VerificationExpiry del correo.</summary>
        public const string VerificationExpiry = "Vence en {{minutos}} minutos y admite pocos intentos. Si pides otro, este deja de servir.";

        /// <summary>Texto VerificationSafety del correo.</summary>
        public const string VerificationSafety = "No lo compartas: nadie de {{marca}} te lo pedirá. Si no lo pediste, ignora este correo.";

    }

    /// <summary>Textos informativos de la documentación de la API.</summary>
    public static class ApiDocumentation
    {
        /// <summary>Nombre de la API interna en Swagger.</summary>
        public const string InternalMenu = "API interna";

        /// <summary>Nombre de la API pública en Swagger.</summary>
        public const string PublicMenu = "API pública v1";

        /// <summary>Texto InternalTitle de la documentación.</summary>
        public const string InternalTitle = "InvoiceSystemPE API";

        /// <summary>Texto InternalDescription de la documentación.</summary>
        public const string InternalDescription = "API de facturación electrónica SUNAT (Perú): facturas, boletas, notas de crédito y débito.";

        /// <summary>Texto PublicTitle de la documentación.</summary>
        public const string PublicTitle = "InvoiceSystemPE API pública";

        /// <summary>Texto PublicDescription de la documentación.</summary>
        public const string PublicDescription = "API versionada para integradores. Usa la cabecera X-Api-Key; sus contratos se mantienen compatibles dentro de v1.";

        /// <summary>Texto BearerDescription de la documentación.</summary>
        public const string BearerDescription = "Token de acceso (accessToken) que devuelve POST /api/auth/iniciar-sesion.";

        /// <summary>Texto ApiKeyDescription de la documentación.</summary>
        public const string ApiKeyDescription = "API key de sandbox o producción. Nunca la envíes desde código JavaScript público.";

    }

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

    /// <summary>Mensajes comunes para errores y datos inválidos.</summary>
    public static class Error
    {
        /// <summary>La ruta solicitada no existe.</summary>
        public const string RouteNotFound = "No encontramos la ruta solicitada.";

        /// <summary>La operación no acepta el método HTTP solicitado.</summary>
        public const string MethodNotAllowed = "El método solicitado no está permitido para esta ruta.";

        /// <summary>El valor recibido no puede convertirse o no cumple el formato esperado.</summary>
        public const string InvalidFieldValue = "El valor enviado no es válido o tiene un formato incorrecto.";

        /// <summary>No se pudo completar la operación.</summary>
        public const string Operation = "No se pudo completar la operación.";
        /// <summary>Hay errores de validación en uno o más campos.</summary>
        public const string InvalidData = "Revisa los datos marcados.";

        /// <summary>Mensaje de error para RequestTooLarge.</summary>
        public const string RequestTooLarge = "La solicitud supera el tamaño permitido.";

        /// <summary>Mensaje de error para UnexpectedError.</summary>
        public const string UnexpectedError = "Ocurrió un error inesperado. Comunícate con soporte indicando el código de seguimiento.";

        /// <summary>Mensaje de error para TooManyAttempts.</summary>
        public const string TooManyAttempts = "Demasiados intentos seguidos. Espera y vuelve a intentarlo.";

        /// <summary>Mensaje de error para TransferUnavailable.</summary>
        public const string TransferUnavailable = "La recepción de transferencias no está disponible o su límite no está configurado.";

        /// <summary>Mensaje de error para FormTooLarge.</summary>
        public const string FormTooLarge = "El formulario supera el tamaño permitido.";

        /// <summary>Mensaje de error para UploadLimitUnavailable.</summary>
        public const string UploadLimitUnavailable = "No se pudo verificar el límite de carga. Inténtalo más tarde.";

        /// <summary>Mensaje de error para CompanyChanged.</summary>
        public const string CompanyChanged = "Cambiaste de empresa en otra pestaña. Revisa los datos de la pantalla antes de continuar: no se guardó nada.";

        /// <summary>Mensaje de error para ChangeTemporaryCredential.</summary>
        public const string ChangeTemporaryCredential = "Cambia tu contraseña temporal para continuar.";

        /// <summary>Mensaje de error para PlatformPermissionDenied.</summary>
        public const string PlatformPermissionDenied = "No tienes permiso vigente para esta operación de plataforma.";

        /// <summary>Mensaje de error para ApiRequestLimit.</summary>
        public const string ApiRequestLimit = "La integración alcanzó el límite de solicitudes. Inténtalo más tarde.";

        /// <summary>Mensaje de error para CompanyRequired.</summary>
        public const string CompanyRequired = "Primero elige o registra una empresa.";

        /// <summary>Mensaje de error para SearchTextTooShort.</summary>
        public const string SearchTextTooShort = "Escriba al menos 3 caracteres para buscar.";

        /// <summary>Mensaje de error para VerificationExpired.</summary>
        public const string VerificationExpired = "La verificación venció o se agotaron los intentos. Vuelve a iniciar sesión.";
    }
    /// <summary>Mensajes para la configuración de webhooks.</summary>
    public static class Webhook
    {
        /// <summary>El webhook solicitado no existe o no es accesible.</summary>
        public const string NotFound = "No encontramos el webhook.";

        /// <summary>La dirección indicada no cumple los requisitos de seguridad.</summary>
        public const string InvalidUrl = "Indica una URL HTTPS pública y sin credenciales.";

        /// <summary>Los eventos indicados no corresponden al catálogo permitido.</summary>
        public const string InvalidEvents = "Elige uno o más eventos permitidos.";

        /// <summary>Descripción del evento de estado de comprobante.</summary>
        public const string DocumentStatusChanged = "Cambia el estado de un comprobante en SUNAT";

        /// <summary>Descripción del evento de estado de guía.</summary>
        public const string GuideStatusChanged = "Cambia el estado de una guía de remisión en SUNAT";
    }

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

    /// <summary>Mensajes de gestión de series.</summary>
    public static class Series
    {
        /// <summary>No encontramos la serie.</summary>
        public const string NotFound = "No encontramos la serie.";

        /// <summary>Elige el tipo de comprobante.</summary>
        public const string ChooseDocumentType = "Elige el tipo de comprobante.";

        /// <summary>Escribe un número entre 0 y 99999998 (0 si la serie es nueva).</summary>
        public const string InvalidLastNumber = "Escribe un número entre 0 y 99999998 (0 si la serie es nueva).";
    }

    /// <summary>Mensajes de errores y validaciones de los casos de uso.</summary>
    public static class BusinessErrors
    {
        /// <summary>Mensaje Validation001.</summary>
        public const string Validation001 = "Este enlace de confirmación no es válido o ya venció.";

        /// <summary>Mensaje Validation002.</summary>
        public const string Validation002 = "Este enlace de recuperación no es válido o ya venció.";

        /// <summary>Mensaje Validation003.</summary>
        public const string Validation003 = "Escribe un correo válido. Ejemplo: nombre@empresa.pe";

        /// <summary>Mensaje Conflict001.</summary>
        public const string Conflict001 = "La verificación en dos pasos ya está activa. Desactívala primero si quieres usar otro teléfono.";

        /// <summary>Mensaje Conflict002.</summary>
        public const string Conflict002 = "La verificación en dos pasos ya está activa.";

        /// <summary>Mensaje Conflict003.</summary>
        public const string Conflict003 = "El código QR venció. Vuelve a empezar para generar uno nuevo.";

        /// <summary>Mensaje Conflict004.</summary>
        public const string Conflict004 = "Activa primero la verificación en dos pasos.";

        /// <summary>Mensaje Conflict005.</summary>
        public const string Conflict005 = "La verificación en dos pasos no está disponible para esta cuenta.";

        /// <summary>Mensaje Validation004.</summary>
        public const string Validation004 = "La contraseña no es correcta.";

        /// <summary>Mensaje Validation005.</summary>
        public const string Validation005 = "El código no es correcto. Escribe el de tu aplicación o un código de recuperación.";

        /// <summary>Mensaje Conflict006.</summary>
        public const string Conflict006 = "Tu celular ya está verificado.";

        /// <summary>Mensaje Validation006.</summary>
        public const string Validation006 = "Registra en tu perfil un celular válido. Ejemplo: 987 654 321";

        /// <summary>Mensaje Conflict007.</summary>
        public const string Conflict007 = "La verificación por ese medio todavía no está disponible.";

        /// <summary>Mensaje Conflict008.</summary>
        public const string Conflict008 = "No pudimos enviar el código. Intenta de nuevo en unos minutos.";

        /// <summary>Mensaje Validation007.</summary>
        public const string Validation007 = "Registra en tu perfil un celular válido.";

        /// <summary>Mensaje Validation008.</summary>
        public const string Validation008 = "El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.";

        /// <summary>Mensaje NotFound001.</summary>
        public const string NotFound001 = "No encontramos el comprobante.";

        /// <summary>Mensaje Conflict009.</summary>
        public const string Conflict009 = "Solo puedes compartir comprobantes aceptados por SUNAT.";

        /// <summary>Mensaje NotFound002.</summary>
        public const string NotFound002 = "No encontramos el enlace compartido.";

        /// <summary>Mensaje Conflict010.</summary>
        public const string Conflict010 = "Este enlace compartido ya fue revocado.";

        /// <summary>Mensaje NotFound003.</summary>
        public const string NotFound003 = "El enlace no existe, venció o fue revocado.";

        /// <summary>Mensaje Validation009.</summary>
        public const string Validation009 = "Máximo 80 caracteres.";

        /// <summary>Mensaje NotFound004.</summary>
        public const string NotFound004 = "No encontramos la empresa activa.";

        /// <summary>Mensaje Conflict011.</summary>
        public const string Conflict011 = "Falta configurar el certificado digital y el usuario SOL de la empresa para emitir.";

        /// <summary>Mensaje NotFound005.</summary>
        public const string NotFound005 = "No encontramos la empresa emisora del comprobante.";

        /// <summary>Mensaje Validation010.</summary>
        public const string Validation010 = "Elige factura, boleta, nota de crédito o nota de débito.";

        /// <summary>Mensaje Validation011.</summary>
        public const string Validation011 = "Elige contado o crédito.";

        /// <summary>Mensaje Validation012.</summary>
        public const string Validation012 = "Máximo 500 caracteres.";

        /// <summary>Mensaje Validation013.</summary>
        public const string Validation013 = "El descuento debe estar entre 0 y 100%.";

        /// <summary>Mensaje Validation014.</summary>
        public const string Validation014 = "Los anticipos deben ser del mismo cliente de esta factura.";

        /// <summary>Mensaje Validation015.</summary>
        public const string Validation015 = "Elige el motivo de la nota.";

        /// <summary>Mensaje Validation016.</summary>
        public const string Validation016 = "Escribe un sustento de hasta 500 caracteres, sin saltos de línea.";

        /// <summary>Mensaje Validation017.</summary>
        public const string Validation017 = "Elige el comprobante que modifica la nota.";

        /// <summary>Mensaje Validation018.</summary>
        public const string Validation018 = "El comprobante que modifica debe ser una factura electrónica o boleta electrónica de esta empresa.";

        /// <summary>Mensaje Validation019.</summary>
        public const string Validation019 = "Solo puedes modificar un comprobante aceptado por SUNAT.";

        /// <summary>Mensaje Validation020.</summary>
        public const string Validation020 = "Elige la serie.";

        /// <summary>Mensaje Validation021.</summary>
        public const string Validation021 = "Indica un tipo de cambio mayor a cero, con hasta 3 decimales.";

        /// <summary>Mensaje Validation022.</summary>
        public const string Validation022 = "Agrega al menos un producto o servicio.";

        /// <summary>Mensaje Validation023.</summary>
        public const string Validation023 = "Escribe la descripción.";

        /// <summary>Mensaje Validation024.</summary>
        public const string Validation024 = "La cantidad debe ser mayor a cero.";

        /// <summary>Mensaje Validation025.</summary>
        public const string Validation025 = "El precio debe ser mayor a cero.";

        /// <summary>Mensaje Validation026.</summary>
        public const string Validation026 = "No encontramos el cliente elegido o está desactivado.";

        /// <summary>Mensaje Validation027.</summary>
        public const string Validation027 = "Una factura necesita un cliente con RUC.";

        /// <summary>Mensaje Validation028.</summary>
        public const string Validation028 = "Elige el tipo de documento del cliente.";

        /// <summary>Mensaje Validation029.</summary>
        public const string Validation029 = "Escribe el nombre o la razón social del cliente.";

        /// <summary>Mensaje Validation030.</summary>
        public const string Validation030 = "Máximo 200 caracteres.";

        /// <summary>Mensaje Validation031.</summary>
        public const string Validation031 = "Máximo 250 caracteres.";

        /// <summary>Mensaje Validation032.</summary>
        public const string Validation032 = "La fecha de emisión no puede ser posterior a hoy.";

        /// <summary>Mensaje Validation033.</summary>
        public const string Validation033 = "Los anticipos solo se descuentan en una factura electrónica.";

        /// <summary>Mensaje Validation034.</summary>
        public const string Validation034 = "Una factura de anticipo no puede descontar otros anticipos.";

        /// <summary>Mensaje Validation035.</summary>
        public const string Validation035 = "Elige cada anticipo una sola vez (hasta 20).";

        /// <summary>Mensaje Conflict012.</summary>
        public const string Conflict012 = "El envío de correos todavía no está configurado. Descarga el PDF y compártelo por otro medio.";

        /// <summary>Mensaje Conflict013.</summary>
        public const string Conflict013 = "Solo se envían por correo los comprobantes aceptados por SUNAT.";

        /// <summary>Mensaje Validation036.</summary>
        public const string Validation036 = "Escribe el correo del cliente. Ejemplo: cliente@empresa.pe";

        /// <summary>Mensaje Conflict014.</summary>
        public const string Conflict014 = "No encontramos el XML del comprobante. Descárgalo e intenta de nuevo más tarde.";

        /// <summary>Mensaje Validation037.</summary>
        public const string Validation037 = "Elige un período válido de hasta doce meses.";

        /// <summary>Mensaje NotFound006.</summary>
        public const string NotFound006 = "No hay XML, CDR ni PDF disponibles en el período solicitado.";

        /// <summary>Mensaje Validation038.</summary>
        public const string Validation038 = "Completa usuario SOL, clave SOL, certificado y contraseña.";

        /// <summary>Mensaje Validation039.</summary>
        public const string Validation039 = "El certificado pesa más de 100 KB. Revisa que sea el archivo .pfx de tu certificado digital.";

        /// <summary>Mensaje Validation040.</summary>
        public const string Validation040 = "El usuario SOL debe tener como máximo 20 caracteres.";

        /// <summary>Mensaje Validation041.</summary>
        public const string Validation041 = "El certificado .pfx o su contraseña no son válidos.";

        /// <summary>Mensaje Validation042.</summary>
        public const string Validation042 = "El nombre del titular del certificado es demasiado largo para registrarlo.";

        /// <summary>Mensaje Validation043.</summary>
        public const string Validation043 = "El certificado digital todavía no está vigente o ya venció.";

        /// <summary>Mensaje Validation044.</summary>
        public const string Validation044 = "El certificado debe contener una clave privada RSA para firmar los documentos.";

        /// <summary>Mensaje Conflict015.</summary>
        public const string Conflict015 = "La empresa dejó de estar activa durante el registro de credenciales.";

        /// <summary>Mensaje Validation045.</summary>
        public const string Validation045 = "Escribe un RUC válido de 11 dígitos.";

        /// <summary>Mensaje NotFound007.</summary>
        public const string NotFound007 = "No encontramos el RUC. Completa los datos manualmente.";

        /// <summary>Mensaje NotFound008.</summary>
        public const string NotFound008 = "No encontramos tu usuario. Vuelve a iniciar sesión.";

        /// <summary>Mensaje Forbidden001.</summary>
        public const string Forbidden001 = "La cuenta o el usuario no están disponibles.";

        /// <summary>Mensaje Conflict016.</summary>
        public const string Conflict016 = "Ya registraste una empresa con ese RUC. Búscala en el selector de empresas.";

        /// <summary>Mensaje NotFound009.</summary>
        public const string NotFound009 = "No encontramos la empresa.";

        /// <summary>Mensaje NotFound010.</summary>
        public const string NotFound010 = "No encontramos tu acceso a esta empresa.";

        /// <summary>Mensaje Conflict017.</summary>
        public const string Conflict017 = "No puedes salir porque eres el último administrador activo. Da acceso de administrador a otra persona o desactiva la empresa.";

        /// <summary>Mensaje Forbidden002.</summary>
        public const string Forbidden002 = "Solo la persona propietaria de la cuenta puede desactivar esta empresa.";

        /// <summary>Mensaje Conflict018.</summary>
        public const string Conflict018 = "La empresa ya no está activa o la cuenta cambió.";

        /// <summary>Mensaje Validation046.</summary>
        public const string Validation046 = "Escribe un correo válido. Ejemplo: ventas@empresa.pe";

        /// <summary>Mensaje Validation047.</summary>
        public const string Validation047 = "Escribe solo números (puede empezar con +). Ejemplo: 01 234 5678";

        /// <summary>Mensaje Validation048.</summary>
        public const string Validation048 = "Escribe el número de la cuenta de detracciones del Banco de la Nación (solo números y guiones).";

        /// <summary>Mensaje Validation049.</summary>
        public const string Validation049 = "Elige el distrito del domicilio fiscal.";

        /// <summary>Mensaje Validation050.</summary>
        public const string Validation050 = "Selecciona una empresa activa.";

        /// <summary>Mensaje Validation051.</summary>
        public const string Validation051 = "El tipo de guía no es válido.";

        /// <summary>Mensaje Conflict019.</summary>
        public const string Conflict019 = "La clave de idempotencia ya corresponde a una solicitud diferente.";

        /// <summary>Mensaje Validation052.</summary>
        public const string Validation052 = "El motivo de traslado no es válido.";

        /// <summary>Mensaje Validation053.</summary>
        public const string Validation053 = "La serie indicada no está activa para este tipo de guía.";

        /// <summary>Mensaje Conflict020.</summary>
        public const string Conflict020 = "La guía cambió mientras se registraba.";

        /// <summary>Mensaje NotFound011.</summary>
        public const string NotFound011 = "No encontramos la guía de remisión.";

        /// <summary>Mensaje Conflict021.</summary>
        public const string Conflict021 = "La guía ya fue aceptada por SUNAT.";

        /// <summary>Mensaje Conflict022.</summary>
        public const string Conflict022 = "Configura el certificado digital y usuario SOL antes de enviar la guía.";

        /// <summary>Mensaje NotFound012.</summary>
        public const string NotFound012 = "No encontramos el archivo de esta guía.";

        /// <summary>Mensaje Forbidden003.</summary>
        public const string Forbidden003 = "El usuario no está disponible para administrar integraciones.";

        /// <summary>Mensaje Validation054.</summary>
        public const string Validation054 = "Selecciona un ambiente válido para la integración.";

        /// <summary>Mensaje Validation055.</summary>
        public const string Validation055 = "Selecciona al menos un permiso para esta integración.";

        /// <summary>Mensaje Validation056.</summary>
        public const string Validation056 = "Escribe un nombre de hasta 80 caracteres para identificar esta integración.";

        /// <summary>Mensaje Validation057.</summary>
        public const string Validation057 = "La fecha de vencimiento debe ser futura.";

        /// <summary>Mensaje NotFound013.</summary>
        public const string NotFound013 = "No encontramos la API key.";

        /// <summary>Mensaje NotFound014.</summary>
        public const string NotFound014 = "No encontramos el lote.";

        /// <summary>Mensaje Conflict023.</summary>
        public const string Conflict023 = "Solo puedes anular un comprobante aceptado por SUNAT.";

        /// <summary>Mensaje Validation058.</summary>
        public const string Validation058 = "Escribe un motivo de hasta 100 caracteres, sin saltos de línea.";

        /// <summary>Mensaje Validation059.</summary>
        public const string Validation059 = "Escribe tus nombres.";

        /// <summary>Mensaje Validation060.</summary>
        public const string Validation060 = "Escribe solo números (puede empezar con +). Ejemplo: 987 654 321";

        /// <summary>Mensaje Validation061.</summary>
        public const string Validation061 = "La contraseña nueva debe ser distinta de la actual.";

        /// <summary>Mensaje Validation062.</summary>
        public const string Validation062 = "La contraseña actual no es correcta.";

        /// <summary>Mensaje Validation063.</summary>
        public const string Validation063 = "La fecha final debe ser igual o posterior a la inicial.";

        /// <summary>Mensaje Validation064.</summary>
        public const string Validation064 = "Elige un período de hasta 12 meses para mantener el reporte ágil.";

        /// <summary>Mensaje Validation065.</summary>
        public const string Validation065 = "El registro del SIRE se genera por mes: elige fechas del mismo mes.";

        /// <summary>Mensaje Validation066.</summary>
        public const string Validation066 = "Indica usuario, ticket y operador de soporte válidos.";

        /// <summary>Mensaje Conflict024.</summary>
        public const string Conflict024 = "Ya se inicializó la plataforma o el usuario no está activo con MFA.";

        /// <summary>Mensaje Validation067.</summary>
        public const string Validation067 = "Indica otro usuario, un permiso permitido, motivo y vencimiento UTC futuro si corresponde.";

        /// <summary>Mensaje Conflict025.</summary>
        public const string Conflict025 = "No se pudo modificar el permiso. Verifica la autorización y el estado del usuario.";

        /// <summary>Mensaje Validation068.</summary>
        public const string Validation068 = "Ya existe un perfil con ese nombre.";

        /// <summary>Mensaje NotFound015.</summary>
        public const string NotFound015 = "No encontramos el perfil.";

        /// <summary>Mensaje Forbidden004.</summary>
        public const string Forbidden004 = "El perfil Administrador tiene siempre todos los permisos y no se modifica.";

        /// <summary>Mensaje Forbidden005.</summary>
        public const string Forbidden005 = "El perfil Administrador no se puede eliminar.";

        /// <summary>Mensaje Conflict026.</summary>
        public const string Conflict026 = "Hay usuarios con este perfil. Cámbiales el perfil antes de eliminarlo.";

        /// <summary>Mensaje Conflict027.</summary>
        public const string Conflict027 = "Este perfil conserva accesos históricos y no se puede eliminar.";

        /// <summary>Mensaje Validation069.</summary>
        public const string Validation069 = "Elige un perfil.";

        /// <summary>Mensaje Forbidden006.</summary>
        public const string Forbidden006 = "Esa cuenta está desactivada. Comunícate con soporte.";

        /// <summary>Mensaje Conflict028.</summary>
        public const string Conflict028 = "Esa persona ya tiene acceso a esta empresa.";

        /// <summary>Mensaje Forbidden007.</summary>
        public const string Forbidden007 = "No puedes cambiar tu propio acceso. Pídeselo a otro administrador.";

        /// <summary>Mensaje NotFound016.</summary>
        public const string NotFound016 = "Esa persona no tiene acceso a esta empresa.";

        /// <summary>Mensaje Forbidden008.</summary>
        public const string Forbidden008 = "La empresa debe tener al menos un administrador activo.";

        /// <summary>Mensaje Forbidden009.</summary>
        public const string Forbidden009 = "No puedes quitarte el acceso a ti mismo.";

        /// <summary>Mensaje Forbidden010.</summary>
        public const string Forbidden010 = "No puedes restablecer tu propio acceso. Usa \"¿Olvidaste tu contraseña?\" o tus códigos de recuperación.";

        /// <summary>Mensaje Forbidden011.</summary>
        public const string Forbidden011 = "Esa persona administra su propia cuenta o trabaja también con otras empresas: debe recuperar su acceso con \"¿Olvidaste tu contraseña?\" o con soporte.";

        /// <summary>Mensaje Validation070.</summary>
        public const string Validation070 = "Escribe el nombre del perfil. Ejemplo: Caja";

        /// <summary>Mensaje Validation071.</summary>
        public const string Validation071 = "Máximo 60 caracteres.";

        /// <summary>Mensaje Validation072.</summary>
        public const string Validation072 = "Marca al menos un permiso.";

        /// <summary>Mensaje NotFound017.</summary>
        public const string NotFound017 = "No existe una cuenta con ese correo.";

        /// <summary>Mensaje Conflict029.</summary>
        public const string Conflict029 = "La cuenta está desactivada: reactívala antes de restablecer el acceso.";

        /// <summary>Mensaje Validation073.</summary>
        public const string Validation073 = "El token de pago de prueba no es válido.";

        /// <summary>Mensaje Validation074.</summary>
        public const string Validation074 = "El identificador del dispositivo no es válido.";

        /// <summary>Mensaje Forbidden012.</summary>
        public const string Forbidden012 = "Solo el propietario puede gestionar el pago.";

        /// <summary>Mensaje NotFound018.</summary>
        public const string NotFound018 = "No encontramos la orden de contratación.";

        /// <summary>Mensaje Conflict030.</summary>
        public const string Conflict030 = "La propuesta personalizada ya no está vigente o sus condiciones cambiaron.";

        /// <summary>Mensaje Conflict031.</summary>
        public const string Conflict031 = "Revisa y confirma las condiciones de la orden.";

        /// <summary>Mensaje Conflict032.</summary>
        public const string Conflict032 = "La orden está asociada a otro medio de pago.";

        /// <summary>Mensaje Conflict033.</summary>
        public const string Conflict033 = "La orden venció. Consulta el plan nuevamente.";

        /// <summary>Mensaje Conflict034.</summary>
        public const string Conflict034 = "La reserva del cupón ya no está disponible.";

        /// <summary>Mensaje Conflict035.</summary>
        public const string Conflict035 = "Acepta primero las condiciones completas del cambio de plan.";

        /// <summary>Mensaje Conflict036.</summary>
        public const string Conflict036 = "El plan cambió. Consulta nuevamente antes de continuar.";

        /// <summary>Mensaje Conflict037.</summary>
        public const string Conflict037 = "Los cargos de prueba no están disponibles.";

        /// <summary>Mensaje Forbidden013.</summary>
        public const string Forbidden013 = "No encontramos un titular activo para el pago.";

        /// <summary>Mensaje Conflict038.</summary>
        public const string Conflict038 = "Hay otro pago pendiente o el plan cambió. Consulta tus órdenes.";

        /// <summary>Mensaje Validation075.</summary>
        public const string Validation075 = "Los datos de la autenticación no son válidos.";

        /// <summary>Mensaje Conflict039.</summary>
        public const string Conflict039 = "La autenticación 3DS todavía no está habilitada.";

        /// <summary>Mensaje Forbidden014.</summary>
        public const string Forbidden014 = "Solo el propietario puede continuar el pago.";

        /// <summary>Mensaje NotFound019.</summary>
        public const string NotFound019 = "No encontramos un cargo pendiente de autenticación para esta orden.";

        /// <summary>Mensaje Conflict040.</summary>
        public const string Conflict040 = "La autorización o el intento ya no están vigentes, o los datos no coinciden. Consulta el estado antes de continuar.";

        /// <summary>Mensaje Forbidden015.</summary>
        public const string Forbidden015 = "Solo el propietario puede consultar el pago.";

        /// <summary>Mensaje NotFound020.</summary>
        public const string NotFound020 = "No encontramos un cargo para esta orden.";

        /// <summary>Mensaje Conflict041.</summary>
        public const string Conflict041 = "El cargo requiere revisión antes de aplicarse.";

        /// <summary>Mensaje Conflict042.</summary>
        public const string Conflict042 = "El cargo no coincide con un intento local.";

        /// <summary>Mensaje Conflict043.</summary>
        public const string Conflict043 = "El intento cambió o el cargo ya está vinculado.";

        /// <summary>Mensaje Conflict044.</summary>
        public const string Conflict044 = "La referencia no coincide con el intento.";

        /// <summary>Mensaje Conflict045.</summary>
        public const string Conflict045 = "El cargo aún no pudo verificarse o requiere conciliación.";

        /// <summary>Mensaje Conflict046.</summary>
        public const string Conflict046 = "El cargo consultado no es válido.";

        /// <summary>Mensaje Conflict047.</summary>
        public const string Conflict047 = "La incidencia no coincide con un pago verificado y requiere revisión.";

        /// <summary>Mensaje Conflict048.</summary>
        public const string Conflict048 = "La orden está asociada a otro medio de pago o requiere conciliación.";

        /// <summary>Mensaje Validation076.</summary>
        public const string Validation076 = "Ingresa un número de contacto válido para el pago.";

        /// <summary>Mensaje Forbidden016.</summary>
        public const string Forbidden016 = "Solo el propietario de la cuenta puede gestionar el pago.";

        /// <summary>Mensaje Conflict049.</summary>
        public const string Conflict049 = "Revisa y confirma las condiciones actuales de la orden antes de continuar.";

        /// <summary>Mensaje Conflict050.</summary>
        public const string Conflict050 = "Este intento requiere conciliación antes de continuar.";

        /// <summary>Mensaje Conflict051.</summary>
        public const string Conflict051 = "La solicitud venció o no está configurada su vigencia. Consulta el plan nuevamente.";

        /// <summary>Mensaje Conflict052.</summary>
        public const string Conflict052 = "El ciclo de la orden no es válido.";

        /// <summary>Mensaje Conflict053.</summary>
        public const string Conflict053 = "El plan o su precio cambió. Consulta nuevamente antes de continuar.";

        /// <summary>Mensaje Conflict054.</summary>
        public const string Conflict054 = "El pago de prueba todavía no está configurado.";

        /// <summary>Mensaje Forbidden017.</summary>
        public const string Forbidden017 = "No encontramos un titular activo para preparar el pago.";

        /// <summary>Mensaje Conflict055.</summary>
        public const string Conflict055 = "Hay otro pago pendiente o el plan de la cuenta cambió. Consulta tus órdenes antes de continuar.";

        /// <summary>Mensaje Conflict056.</summary>
        public const string Conflict056 = "La orden ya tiene un intento de otro medio de pago.";

        /// <summary>Mensaje Forbidden018.</summary>
        public const string Forbidden018 = "Solo el propietario de la cuenta puede consultar el pago.";

        /// <summary>Mensaje NotFound021.</summary>
        public const string NotFound021 = "No encontramos un intento de pago para esta orden.";

        /// <summary>Mensaje Forbidden019.</summary>
        public const string Forbidden019 = "Solo el propietario de la cuenta puede verificar el pago.";

        /// <summary>Mensaje Validation077.</summary>
        public const string Validation077 = "La referencia de prueba no es válida.";

        /// <summary>Mensaje NotFound022.</summary>
        public const string NotFound022 = "No encontramos un intento para esta referencia.";

        /// <summary>Mensaje Conflict057.</summary>
        public const string Conflict057 = "La orden consultada requiere conciliación.";

        /// <summary>Mensaje Conflict058.</summary>
        public const string Conflict058 = "La orden consultada no coincide con un intento local.";

        /// <summary>Mensaje Conflict059.</summary>
        public const string Conflict059 = "El intento cambió o la referencia ya está vinculada.";

        /// <summary>Mensaje Conflict060.</summary>
        public const string Conflict060 = "El intento aún se está preparando o no coincide con la referencia.";

        /// <summary>Mensaje Conflict061.</summary>
        public const string Conflict061 = "El pago aún requiere conciliación.";

        /// <summary>Mensaje Conflict062.</summary>
        public const string Conflict062 = "El checkout aún no está preparado o requiere conciliación.";

        /// <summary>Mensaje Conflict063.</summary>
        public const string Conflict063 = "La verificación de pago de prueba todavía no está configurada.";

        /// <summary>Mensaje Conflict064.</summary>
        public const string Conflict064 = "No se pudo consultar el pago con el proveedor. Inténtalo más tarde.";

        /// <summary>Mensaje Conflict065.</summary>
        public const string Conflict065 = "Los datos informados por el proveedor no coinciden con la orden. Solicita asistencia.";

        /// <summary>Mensaje Conflict066.</summary>
        public const string Conflict066 = "El proveedor todavía no confirma el pago.";

        /// <summary>Mensaje Validation078.</summary>
        public const string Validation078 = "Ingresa una referencia de orden de prueba válida.";

        /// <summary>Mensaje Forbidden020.</summary>
        public const string Forbidden020 = "Solo el propietario de la cuenta puede conciliar el pago.";

        /// <summary>Mensaje Conflict067.</summary>
        public const string Conflict067 = "El intento corresponde a otro medio de pago.";

        /// <summary>Mensaje Conflict068.</summary>
        public const string Conflict068 = "El intento no está disponible para conciliación o la pasarela no está configurada.";

        /// <summary>Mensaje Conflict069.</summary>
        public const string Conflict069 = "No se pudo consultar la referencia con el proveedor. Inténtalo más tarde.";

        /// <summary>Mensaje Conflict070.</summary>
        public const string Conflict070 = "El proveedor no confirma un pago coincidente con esta orden.";

        /// <summary>Mensaje Conflict071.</summary>
        public const string Conflict071 = "La referencia ya está vinculada o el intento cambió. Consulta el estado antes de continuar.";

        /// <summary>Mensaje Validation079.</summary>
        public const string Validation079 = "Indica la orden, una referencia de prueba válida y el motivo de la consulta.";

        /// <summary>Mensaje Forbidden021.</summary>
        public const string Forbidden021 = "El operador no está disponible.";

        /// <summary>Mensaje NotFound023.</summary>
        public const string NotFound023 = "No encontramos un intento compatible con la referencia.";

        /// <summary>Mensaje Conflict072.</summary>
        public const string Conflict072 = "La referencia no coincide con la orden consultada.";

        /// <summary>Mensaje Conflict073.</summary>
        public const string Conflict073 = "La referencia no coincide con el cargo consultado.";

        /// <summary>Mensaje Conflict074.</summary>
        public const string Conflict074 = "No se pudo verificar la referencia con el proveedor. Inténtalo más tarde.";

        /// <summary>Mensaje Conflict075.</summary>
        public const string Conflict075 = "La pasarela de prueba no está disponible.";

        /// <summary>Mensaje Validation080.</summary>
        public const string Validation080 = "Indica el motivo y confirma que revisaste en el proveedor que no hubo cobro.";

        /// <summary>Mensaje Conflict076.</summary>
        public const string Conflict076 = "El cierre de intentos está deshabilitado hasta definir el plazo de gracia (Pagos:Conciliacion:HorasGraciaCierre).";

        /// <summary>Mensaje NotFound024.</summary>
        public const string NotFound024 = "No encontramos un intento de pago para la orden.";

        /// <summary>Mensaje Conflict077.</summary>
        public const string Conflict077 = "El proveedor informa un pago o no confirma la orden: concíliala en lugar de cerrarla.";

        /// <summary>Mensaje Conflict078.</summary>
        public const string Conflict078 = "El proveedor informa un cobro o no confirma el cargo: concílialo en lugar de cerrarlo.";

        /// <summary>Mensaje Conflict079.</summary>
        public const string Conflict079 = "No se pudo consultar al proveedor; el intento sigue abierto. Inténtalo más tarde.";

        /// <summary>Mensaje Conflict080.</summary>
        public const string Conflict080 = "El intento tiene un pago verificado: concílialo en lugar de cerrarlo.";

        /// <summary>Mensaje Conflict081.</summary>
        public const string Conflict081 = "Todavía puede llegar un cobro de este intento. Espera a que venza el plazo de gracia.";

        /// <summary>Mensaje Conflict082.</summary>
        public const string Conflict082 = "El estado del intento no permite cerrarlo.";

        /// <summary>Mensaje Validation081.</summary>
        public const string Validation081 = "Indica la tarjeta y el motivo de revisión.";

        /// <summary>Mensaje NotFound025.</summary>
        public const string NotFound025 = "No encontramos una eliminación pendiente de revisión.";

        /// <summary>Mensaje Conflict083.</summary>
        public const string Conflict083 = "La tarjeta no coincide con el cliente de la cuenta.";

        /// <summary>Mensaje Conflict084.</summary>
        public const string Conflict084 = "No se pudo verificar el estado con el proveedor; la eliminación permanece pendiente.";

        /// <summary>Mensaje Validation082.</summary>
        public const string Validation082 = "Indica una referencia de prueba y el motivo de revisión.";

        /// <summary>Mensaje NotFound026.</summary>
        public const string NotFound026 = "No encontramos un registro de tarjeta conciliable.";

        /// <summary>Mensaje Conflict085.</summary>
        public const string Conflict085 = "La tarjeta no coincide con el cliente de la cuenta o sus datos son inválidos.";

        /// <summary>Mensaje Conflict086.</summary>
        public const string Conflict086 = "El registro cambió durante la revisión.";

        /// <summary>Mensaje Conflict087.</summary>
        public const string Conflict087 = "No se pudo verificar la tarjeta con el proveedor.";

        /// <summary>Mensaje Validation083.</summary>
        public const string Validation083 = "Selecciona un plan y ciclo válidos.";

        /// <summary>Mensaje Forbidden022.</summary>
        public const string Forbidden022 = "Solo el propietario puede consultar un cambio de plan.";

        /// <summary>Mensaje Conflict088.</summary>
        public const string Conflict088 = "Se necesita un período vigente con sus condiciones registradas para calcular el cambio.";

        /// <summary>Mensaje NotFound027.</summary>
        public const string NotFound027 = "El plan seleccionado no está disponible.";

        /// <summary>Mensaje Validation084.</summary>
        public const string Validation084 = "Selecciona un plan de pago con precio disponible.";

        /// <summary>Mensaje Conflict089.</summary>
        public const string Conflict089 = "El crédito tiene una devolución registrada y requiere revisión antes de una mejora inmediata.";

        /// <summary>Mensaje Conflict090.</summary>
        public const string Conflict090 = "El cambio inmediato solo admite una mejora del mismo ciclo; consulta el cambio al finalizar el período.";

        /// <summary>Mensaje Conflict091.</summary>
        public const string Conflict091 = "El plan seleccionado reduce capacidades contratadas. Puedes consultar el cambio al finalizar el período.";

        /// <summary>Mensaje Conflict092.</summary>
        public const string Conflict092 = "El crédito disponible supera el costo del cambio. Contacta a soporte para conservar el saldo.";

        /// <summary>Mensaje Validation085.</summary>
        public const string Validation085 = "Indica un código de cupón válido.";

        /// <summary>Mensaje NotFound028.</summary>
        public const string NotFound028 = "El cupón no está disponible para esta contratación.";

        /// <summary>Mensaje Validation086.</summary>
        public const string Validation086 = "Selecciona un plan disponible.";

        /// <summary>Mensaje Validation087.</summary>
        public const string Validation087 = "Selecciona un ciclo mensual o anual.";

        /// <summary>Mensaje Forbidden023.</summary>
        public const string Forbidden023 = "Solo el propietario de la cuenta puede consultar la contratación de un plan.";

        /// <summary>Mensaje NotFound029.</summary>
        public const string NotFound029 = "No encontramos la cuenta de la empresa activa.";

        /// <summary>Mensaje Conflict093.</summary>
        public const string Conflict093 = "La cotización de cambios para planes contratados aún no está disponible.";

        /// <summary>Mensaje Validation088.</summary>
        public const string Validation088 = "Indica una solicitud válida.";

        /// <summary>Mensaje Forbidden024.</summary>
        public const string Forbidden024 = "Solo el propietario puede consultar cambios de la cuenta.";

        /// <summary>Mensaje Conflict094.</summary>
        public const string Conflict094 = "La propuesta o el período no permiten una mejora inmediata. Puedes consultar el cambio al finalizar.";

        /// <summary>Mensaje Conflict095.</summary>
        public const string Conflict095 = "Los límites, el ciclo o el saldo no permiten una mejora inmediata. Consulta el cambio al finalizar o solicita asistencia.";

        /// <summary>Mensaje Validation089.</summary>
        public const string Validation089 = "La promoción solo se consulta para renovar al finalizar el período.";

        /// <summary>Mensaje Conflict096.</summary>
        public const string Conflict096 = "La promoción requiere renovar el mismo plan y ciclo.";

        /// <summary>Mensaje NotFound030.</summary>
        public const string NotFound030 = "Este período no tiene una promoción aplicable.";

        /// <summary>Mensaje Validation090.</summary>
        public const string Validation090 = "Revisa el código, porcentaje, fechas UTC, duración y destinatario.";

        /// <summary>Mensaje Conflict097.</summary>
        public const string Conflict097 = "No se pudo crear el cupón. Verifica el permiso, el código, el plan y la cuenta.";

        /// <summary>Mensaje Validation091.</summary>
        public const string Validation091 = "Selecciona un cupón válido.";

        /// <summary>Mensaje Conflict098.</summary>
        public const string Conflict098 = "No se pudo desactivar el cupón. Verifica que exista y que el permiso siga vigente.";

        /// <summary>Mensaje Validation092.</summary>
        public const string Validation092 = "Revisa la entidad, titular, moneda y números de cuenta.";

        /// <summary>Mensaje Forbidden025.</summary>
        public const string Forbidden025 = "El operador ya no tiene permiso para administrar destinos.";

        /// <summary>Mensaje Validation093.</summary>
        public const string Validation093 = "Selecciona un destino válido.";

        /// <summary>Mensaje Conflict099.</summary>
        public const string Conflict099 = "El destino no existe o ya está desactivado.";

        /// <summary>Mensaje Forbidden026.</summary>
        public const string Forbidden026 = "Solo el propietario de la cuenta puede consultar los medios de pago.";

        /// <summary>Mensaje Validation094.</summary>
        public const string Validation094 = "Indica un código y nombre válidos para la entidad financiera.";

        /// <summary>Mensaje Conflict100.</summary>
        public const string Conflict100 = "Ya existe una entidad con ese código o nombre.";

        /// <summary>Mensaje Conflict101.</summary>
        public const string Conflict101 = "No se pudo crear la entidad. Verifica que el permiso siga vigente y que el código y nombre no estén en uso.";

        /// <summary>Mensaje Validation095.</summary>
        public const string Validation095 = "Indica un nombre válido para la entidad financiera.";

        /// <summary>Mensaje NotFound031.</summary>
        public const string NotFound031 = "No encontramos la entidad financiera.";

        /// <summary>Mensaje Conflict102.</summary>
        public const string Conflict102 = "Ya existe una entidad con ese nombre.";

        /// <summary>Mensaje Conflict103.</summary>
        public const string Conflict103 = "No se pudo actualizar la entidad. Verifica que el permiso siga vigente y que el nombre no esté en uso.";

        /// <summary>Mensaje Validation096.</summary>
        public const string Validation096 = "Indica una reserva de renovación válida.";

        /// <summary>Mensaje Conflict104.</summary>
        public const string Conflict104 = "El envío de renovación de prueba no está disponible.";

        /// <summary>Mensaje Conflict105.</summary>
        public const string Conflict105 = "La reserva ya fue tomada o sus condiciones cambiaron.";

        /// <summary>Mensaje Forbidden027.</summary>
        public const string Forbidden027 = "Solo el propietario de la cuenta puede consultar los datos de pago.";

        /// <summary>Mensaje Forbidden028.</summary>
        public const string Forbidden028 = "Solo el propietario puede confirmar esta orden.";

        /// <summary>Mensaje Conflict106.</summary>
        public const string Conflict106 = "Revisa y confirma las condiciones completas de la orden.";

        /// <summary>Mensaje Conflict107.</summary>
        public const string Conflict107 = "La reserva venció, cambió o requiere revisión.";

        /// <summary>Mensaje Forbidden029.</summary>
        public const string Forbidden029 = "Solo el propietario puede liberar la reserva.";

        /// <summary>Mensaje Conflict108.</summary>
        public const string Conflict108 = "La reserva no se puede liberar o requiere conciliación del pago.";

        /// <summary>Mensaje Validation097.</summary>
        public const string Validation097 = "Revisa el plan, cupón, importes y clave de solicitud.";

        /// <summary>Mensaje Forbidden030.</summary>
        public const string Forbidden030 = "Solo el propietario puede reservar un cupón.";

        /// <summary>Mensaje Conflict109.</summary>
        public const string Conflict109 = "La vigencia de la reserva no está configurada correctamente.";

        /// <summary>Mensaje Conflict110.</summary>
        public const string Conflict110 = "El cupón, el plan o la cotización ya no están disponibles; actualiza la consulta.";

        /// <summary>Mensaje Forbidden031.</summary>
        public const string Forbidden031 = "Solo el propietario puede aplicar este cambio.";

        /// <summary>Mensaje Conflict111.</summary>
        public const string Conflict111 = "El cambio no está aceptado, venció o requiere revisión.";

        /// <summary>Mensaje Validation098.</summary>
        public const string Validation098 = "Revisa y acepta las condiciones completas del cambio.";

        /// <summary>Mensaje Forbidden032.</summary>
        public const string Forbidden032 = "Solo el propietario puede aceptar un cambio de plan.";

        /// <summary>Mensaje Forbidden033.</summary>
        public const string Forbidden033 = "Solo el propietario activo puede aceptar un cambio de plan.";

        /// <summary>Mensaje NotFound032.</summary>
        public const string NotFound032 = "No encontramos la orden de cambio.";

        /// <summary>Mensaje Conflict112.</summary>
        public const string Conflict112 = "Las condiciones no coinciden con la orden. Revísalas nuevamente.";

        /// <summary>Mensaje Conflict113.</summary>
        public const string Conflict113 = "La propuesta o el período cambió. Revisa el cambio de plan.";

        /// <summary>Mensaje Conflict114.</summary>
        public const string Conflict114 = "La cotización venció o sus condiciones cambiaron. Solicita una nueva.";

        /// <summary>Mensaje Conflict115.</summary>
        public const string Conflict115 = "La promoción o el importe cambiaron. Solicita una nueva cotización.";

        /// <summary>Mensaje Conflict116.</summary>
        public const string Conflict116 = "El período de origen cambió. Solicita una nueva cotización.";

        /// <summary>Mensaje Conflict117.</summary>
        public const string Conflict117 = "El crédito o el costo cambió. Solicita una nueva cotización.";

        /// <summary>Mensaje Validation099.</summary>
        public const string Validation099 = "Selecciona el plan, confirma el importe y proporciona una clave de solicitud.";

        /// <summary>Mensaje Forbidden034.</summary>
        public const string Forbidden034 = "Solo el propietario puede solicitar un cambio de plan.";

        /// <summary>Mensaje Forbidden035.</summary>
        public const string Forbidden035 = "Solo el propietario activo puede solicitar un cambio de plan.";

        /// <summary>Mensaje Conflict118.</summary>
        public const string Conflict118 = "La cotización cambió o ya no está disponible. Consulta nuevamente antes de continuar.";

        /// <summary>Mensaje Conflict119.</summary>
        public const string Conflict119 = "La vigencia de la cotización no está configurada correctamente.";

        /// <summary>Mensaje Conflict120.</summary>
        public const string Conflict120 = "El período o el plan cambió. Consulta nuevamente.";

        /// <summary>Mensaje Conflict121.</summary>
        public const string Conflict121 = "La promoción cambió. Consulta nuevamente antes de continuar.";

        /// <summary>Mensaje Conflict122.</summary>
        public const string Conflict122 = "Esta clave ya corresponde a otra solicitud. Genera una nueva clave para continuar.";

        /// <summary>Mensaje Validation100.</summary>
        public const string Validation100 = "Indica una página válida y un tamaño entre 1 y 100.";

        /// <summary>Mensaje Forbidden036.</summary>
        public const string Forbidden036 = "Solo el propietario puede consultar las órdenes de la cuenta.";

        /// <summary>Mensaje Validation101.</summary>
        public const string Validation101 = "Selecciona un plan y ciclo válidos, confirma el precio y proporciona una clave de solicitud.";

        /// <summary>Mensaje Forbidden037.</summary>
        public const string Forbidden037 = "Solo el propietario de la cuenta puede solicitar un plan.";

        /// <summary>Mensaje Forbidden038.</summary>
        public const string Forbidden038 = "Solo el propietario activo puede solicitar un plan.";

        /// <summary>Mensaje Conflict123.</summary>
        public const string Conflict123 = "Esta clave ya corresponde a una orden con cupón.";

        /// <summary>Mensaje Conflict124.</summary>
        public const string Conflict124 = "El precio cambió. Consulta nuevamente el plan antes de continuar.";

        /// <summary>Mensaje Validation102.</summary>
        public const string Validation102 = "Revisa la cuenta y la paginación de la consulta.";

        /// <summary>Mensaje NotFound033.</summary>
        public const string NotFound033 = "No encontramos la cuenta.";

        /// <summary>Mensaje Validation103.</summary>
        public const string Validation103 = "Revisa la paginación de la consulta.";

        /// <summary>Mensaje Validation104.</summary>
        public const string Validation104 = "Indica el pago y el motivo de la revisión, hasta 500 caracteres.";

        /// <summary>Mensaje Conflict125.</summary>
        public const string Conflict125 = "La incidencia no existe o ya fue revisada.";

        /// <summary>Mensaje Validation105.</summary>
        public const string Validation105 = "Revisa el texto, estado, plazo y paginación de la consulta.";

        /// <summary>Mensaje Validation106.</summary>
        public const string Validation106 = "Indica hasta 20 beneficios válidos de 160 caracteres como máximo.";

        /// <summary>Mensaje Validation107.</summary>
        public const string Validation107 = "Los beneficios no deben repetirse.";

        /// <summary>Mensaje Conflict126.</summary>
        public const string Conflict126 = "El plan no existe o cambió. Actualiza la lista antes de continuar.";

        /// <summary>Mensaje Validation108.</summary>
        public const string Validation108 = "Revisa el nombre, precios, límites y acceso a la API del plan.";

        /// <summary>Mensaje Validation109.</summary>
        public const string Validation109 = "El identificador del evento de prueba no es válido.";

        /// <summary>Mensaje Conflict127.</summary>
        public const string Conflict127 = "No se pudo consultar el evento al proveedor.";

        /// <summary>Mensaje Conflict128.</summary>
        public const string Conflict128 = "El evento consultado no coincide con la notificación.";

        /// <summary>Mensaje Conflict129.</summary>
        public const string Conflict129 = "No se pudo consultar el cargo al proveedor.";

        /// <summary>Mensaje Conflict130.</summary>
        public const string Conflict130 = "El cargo consultado no coincide con el evento.";

        /// <summary>Mensaje Conflict131.</summary>
        public const string Conflict131 = "El evento no identifica el cargo relacionado.";

        /// <summary>Mensaje Conflict132.</summary>
        public const string Conflict132 = "No se pudo consultar la orden al proveedor.";

        /// <summary>Mensaje Conflict133.</summary>
        public const string Conflict133 = "La orden consultada no coincide con el evento.";

        /// <summary>Mensaje Conflict134.</summary>
        public const string Conflict134 = "La recepción de notificaciones de Izipay no está habilitada.";

        /// <summary>Mensaje Validation110.</summary>
        public const string Validation110 = "La notificación no trae una transacción válida.";

        /// <summary>Mensaje Validation111.</summary>
        public const string Validation111 = "La firma de la notificación no es válida.";

        /// <summary>Mensaje Conflict135.</summary>
        public const string Conflict135 = "El intento ya tiene otro pago registrado.";

        /// <summary>Mensaje Validation112.</summary>
        public const string Validation112 = "Revisa precio, moneda, ciclo, límites, condiciones y vencimiento UTC.";

        /// <summary>Mensaje Conflict136.</summary>
        public const string Conflict136 = "El plan base de pago no está disponible.";

        /// <summary>Mensaje Conflict137.</summary>
        public const string Conflict137 = "La solicitud no existe, la cuenta está inactiva o ya tiene una propuesta aceptada.";

        /// <summary>Mensaje Forbidden039.</summary>
        public const string Forbidden039 = "Solo el propietario puede consultar propuestas de la cuenta.";

        /// <summary>Mensaje NotFound034.</summary>
        public const string NotFound034 = "No encontramos una propuesta para esta solicitud.";

        /// <summary>Mensaje Validation113.</summary>
        public const string Validation113 = "Revisa la solicitud, el cursor y el límite.";

        /// <summary>Mensaje Validation114.</summary>
        public const string Validation114 = "Confirma que aceptas la propuesta presentada.";

        /// <summary>Mensaje Forbidden040.</summary>
        public const string Forbidden040 = "Solo el propietario puede aceptar propuestas de la cuenta.";

        /// <summary>Mensaje Conflict138.</summary>
        public const string Conflict138 = "La propuesta no existe, venció o no pertenece a esta cuenta.";

        /// <summary>Mensaje Validation115.</summary>
        public const string Validation115 = "Indica la propuesta y una clave de operación válidas.";

        /// <summary>Mensaje Forbidden041.</summary>
        public const string Forbidden041 = "Solo el propietario puede contratar propuestas de la cuenta.";

        /// <summary>Mensaje Conflict139.</summary>
        public const string Conflict139 = "La propuesta venció, no está aceptada o la cuenta no admite esta contratación.";

        /// <summary>Mensaje Validation116.</summary>
        public const string Validation116 = "Confirma una cotización inmediata válida.";

        /// <summary>Mensaje Conflict140.</summary>
        public const string Conflict140 = "La cotización venció, cambió o requiere revisión. Solicita una nueva.";

        /// <summary>Mensaje Validation117.</summary>
        public const string Validation117 = "Confirma que deseas aplicar la propuesta gratuita.";

        /// <summary>Mensaje Forbidden042.</summary>
        public const string Forbidden042 = "Solo el propietario puede aplicar propuestas de la cuenta.";

        /// <summary>Mensaje Conflict141.</summary>
        public const string Conflict141 = "La propuesta no está disponible para aplicarse o requiere revisión.";

        /// <summary>Mensaje Conflict142.</summary>
        public const string Conflict142 = "Las condiciones de renovación aún no están publicadas.";

        /// <summary>Mensaje Conflict143.</summary>
        public const string Conflict143 = "No se pudo verificar la integridad de las condiciones aceptadas.";

        /// <summary>Mensaje Validation118.</summary>
        public const string Validation118 = "Revisa y acepta las condiciones de renovación.";

        /// <summary>Mensaje Conflict144.</summary>
        public const string Conflict144 = "Las condiciones de renovación no están disponibles o han cambiado.";

        /// <summary>Mensaje Conflict145.</summary>
        public const string Conflict145 = "La tarjeta, el plan o el importe cambiaron, o ya existe una autorización vigente.";

        /// <summary>Mensaje Conflict146.</summary>
        public const string Conflict146 = "No existe una autorización vigente para revocar.";

        /// <summary>Mensaje Forbidden043.</summary>
        public const string Forbidden043 = "Solo el propietario puede consultar la renovación.";

        /// <summary>Mensaje NotFound035.</summary>
        public const string NotFound035 = "No existe una autorización vigente de renovación.";

        /// <summary>Mensaje Conflict147.</summary>
        public const string Conflict147 = "El período, la tarjeta o las condiciones cambiaron. Revisa la autorización.";

        /// <summary>Mensaje Conflict148.</summary>
        public const string Conflict148 = "La propuesta no tiene condiciones de renovación válidas.";

        /// <summary>Mensaje Conflict149.</summary>
        public const string Conflict149 = "El plan o la moneda cambiaron. Revisa la autorización.";

        /// <summary>Mensaje Validation119.</summary>
        public const string Validation119 = "Indica el motivo de la decisión, hasta 500 caracteres.";

        /// <summary>Mensaje Forbidden044.</summary>
        public const string Forbidden044 = "El operador no está disponible para resolver la transferencia.";

        /// <summary>Mensaje NotFound036.</summary>
        public const string NotFound036 = "No encontramos un voucher pendiente con ese identificador.";

        /// <summary>Mensaje Forbidden045.</summary>
        public const string Forbidden045 = "Otro operador debe revisar esta transferencia.";

        /// <summary>Mensaje Validation120.</summary>
        public const string Validation120 = "Indica la entidad, la referencia bancaria y el importe comprobado.";

        /// <summary>Mensaje Validation121.</summary>
        public const string Validation121 = "Selecciona una entidad financiera registrada en el catálogo.";

        /// <summary>Mensaje Conflict150.</summary>
        public const string Conflict150 = "La entidad indicada no corresponde al destino seleccionado para esta transferencia.";

        /// <summary>Mensaje Conflict151.</summary>
        public const string Conflict151 = "La evidencia no está disponible o no coincide con su huella registrada.";

        /// <summary>Mensaje NotFound037.</summary>
        public const string NotFound037 = "No encontramos el voucher.";

        /// <summary>Mensaje Conflict152.</summary>
        public const string Conflict152 = "No se pudo resolver: verifica el importe, la referencia y el estado de la cuenta.";

        /// <summary>Mensaje Validation122.</summary>
        public const string Validation122 = "Revisa y acepta las condiciones de la orden.";

        /// <summary>Mensaje Forbidden046.</summary>
        public const string Forbidden046 = "Solo el propietario de la cuenta puede preparar el pago.";

        /// <summary>Mensaje Conflict153.</summary>
        public const string Conflict153 = "Las condiciones de la orden cambiaron. Revísalas nuevamente.";

        /// <summary>Mensaje Conflict154.</summary>
        public const string Conflict154 = "La sesión de prueba todavía no está configurada.";

        /// <summary>Mensaje Conflict155.</summary>
        public const string Conflict155 = "La solicitud venció. Consulta el plan nuevamente.";

        /// <summary>Mensaje Conflict156.</summary>
        public const string Conflict156 = "El plan, su precio o la vigencia cambiaron. Consulta nuevamente.";

        /// <summary>Mensaje Conflict157.</summary>
        public const string Conflict157 = "Ya existe un intento o las condiciones cambiaron. Consulta el estado antes de continuar.";

        /// <summary>Mensaje Conflict158.</summary>
        public const string Conflict158 = "No se pudo confirmar la preparación. Consulta el intento antes de volver a pagar.";

        /// <summary>Mensaje NotFound038.</summary>
        public const string NotFound038 = "No encontramos un pago con Izipay para esta orden.";

        /// <summary>Mensaje Validation123.</summary>
        public const string Validation123 = "Indica el motivo del cierre, con un máximo de 500 caracteres.";

        /// <summary>Mensaje Conflict159.</summary>
        public const string Conflict159 = "La solicitud ya no se puede cerrar o tiene una propuesta aceptada.";

        /// <summary>Mensaje Validation124.</summary>
        public const string Validation124 = "Revisa el cursor y el límite de resultados.";

        /// <summary>Mensaje Validation125.</summary>
        public const string Validation125 = "Indica cantidades positivas y una descripción válida de hasta 1000 caracteres.";

        /// <summary>Mensaje Forbidden047.</summary>
        public const string Forbidden047 = "Solo el propietario puede solicitar una propuesta para la cuenta.";

        /// <summary>Mensaje Conflict160.</summary>
        public const string Conflict160 = "La cuenta cambió o la clave de operación ya se utilizó con otros datos.";

        /// <summary>Mensaje Forbidden048.</summary>
        public const string Forbidden048 = "Solo el propietario puede retirar solicitudes de la cuenta.";

        /// <summary>Mensaje Conflict161.</summary>
        public const string Conflict161 = "No encontramos la solicitud o ya tiene una propuesta aceptada.";

        /// <summary>Mensaje Forbidden049.</summary>
        public const string Forbidden049 = "Solo el propietario puede consultar las solicitudes de la cuenta.";

        /// <summary>Mensaje Conflict162.</summary>
        public const string Conflict162 = "La cuenta no tiene un plan activo.";

        /// <summary>Mensaje Forbidden050.</summary>
        public const string Forbidden050 = "Tu plan está vencido, cancelado o suspendido. Puedes consultar tus comprobantes, pero no realizar esta operación.";

        /// <summary>Mensaje Forbidden051.</summary>
        public const string Forbidden051 = "Tu plan actual no incluye acceso a la API pública.";

        /// <summary>Mensaje Forbidden052.</summary>
        public const string Forbidden052 = "Alcanzaste el límite de empresas de tu plan.";

        /// <summary>Mensaje Forbidden053.</summary>
        public const string Forbidden053 = "Alcanzaste el límite de usuarios de tu plan.";

        /// <summary>Mensaje Forbidden054.</summary>
        public const string Forbidden054 = "Alcanzaste el límite mensual de comprobantes de tu plan.";

        /// <summary>Mensaje Forbidden055.</summary>
        public const string Forbidden055 = "Alcanzaste el límite de comprobantes de tu período de prueba.";

        /// <summary>Mensaje Conflict163.</summary>
        public const string Conflict163 = "Las condiciones para guardar tarjetas aún no están publicadas.";

        /// <summary>Mensaje Validation126.</summary>
        public const string Validation126 = "Confirma las condiciones y proporciona una clave de operación válida.";

        /// <summary>Mensaje Validation127.</summary>
        public const string Validation127 = "El token de tarjeta de prueba no es válido.";

        /// <summary>Mensaje Validation128.</summary>
        public const string Validation128 = "Completa los datos de contacto para el proveedor de pago.";

        /// <summary>Mensaje Conflict164.</summary>
        public const string Conflict164 = "El registro de tarjetas de prueba no está disponible.";

        /// <summary>Mensaje Conflict165.</summary>
        public const string Conflict165 = "Las condiciones para registrar tarjetas no están disponibles o han cambiado.";

        /// <summary>Mensaje Conflict166.</summary>
        public const string Conflict166 = "La clave de operación ya se utilizó con otras condiciones.";

        /// <summary>Mensaje Forbidden056.</summary>
        public const string Forbidden056 = "Solo el propietario puede consultar las tarjetas de la cuenta.";

        /// <summary>Mensaje Forbidden057.</summary>
        public const string Forbidden057 = "Solo el propietario puede consultar las condiciones aceptadas.";

        /// <summary>Mensaje NotFound039.</summary>
        public const string NotFound039 = "No encontramos la tarjeta en esta cuenta.";

        /// <summary>Mensaje Conflict167.</summary>
        public const string Conflict167 = "La tarjeta cambió de estado o tiene una autorización de renovación vigente. Revócala antes de deshabilitarla.";

        /// <summary>Mensaje Conflict168.</summary>
        public const string Conflict168 = "La tarjeta debe estar deshabilitada y sin otra eliminación pendiente.";

        /// <summary>Mensaje Conflict169.</summary>
        public const string Conflict169 = "La referencia requiere revisión antes de eliminarla.";

        /// <summary>Mensaje Conflict170.</summary>
        public const string Conflict170 = "La tarjeta cambió o ya tiene una eliminación pendiente.";

        /// <summary>Mensaje Conflict171.</summary>
        public const string Conflict171 = "La eliminación quedó pendiente de conciliación; no se reenviará automáticamente.";

        /// <summary>Mensaje Conflict172.</summary>
        public const string Conflict172 = "La confirmación requiere revisión.";

        /// <summary>Mensaje Conflict173.</summary>
        public const string Conflict173 = "La recepción de transferencias aún no está disponible.";

        /// <summary>Mensaje Validation129.</summary>
        public const string Validation129 = "Selecciona la cuenta de destino de la transferencia.";

        /// <summary>Mensaje Validation130.</summary>
        public const string Validation130 = "Adjunta una imagen dentro del tamaño permitido.";

        /// <summary>Mensaje Validation131.</summary>
        public const string Validation131 = "Adjunta un archivo con formato PNG o JPEG.";

        /// <summary>Mensaje Forbidden058.</summary>
        public const string Forbidden058 = "Solo el propietario puede registrar un voucher de esta cuenta.";

        /// <summary>Mensaje Conflict174.</summary>
        public const string Conflict174 = "Revisa y confirma las condiciones de la orden antes de continuar.";

        /// <summary>Mensaje Conflict175.</summary>
        public const string Conflict175 = "No encontramos el destino indicado. Si ya transferiste, contacta a soporte para revisar el pago.";

        /// <summary>Mensaje Validation132.</summary>
        public const string Validation132 = "El archivo no superó el análisis de seguridad.";

        /// <summary>Mensaje Conflict176.</summary>
        public const string Conflict176 = "No se pudo verificar la seguridad del archivo. Inténtalo más tarde.";

        /// <summary>Mensaje Conflict177.</summary>
        public const string Conflict177 = "Existe otro pago pendiente o la cuenta ya no admite esta orden.";

        /// <summary>Mensaje Forbidden059.</summary>
        public const string Forbidden059 = "Solo el propietario puede consultar el voucher de esta cuenta.";

        /// <summary>Mensaje NotFound040.</summary>
        public const string NotFound040 = "No encontramos un voucher para esta orden.";

        /// <summary>Mensaje Validation133.</summary>
        public const string Validation133 = "La acción solo admite minúsculas, números, punto y guion (hasta 80 caracteres).";

        /// <summary>Mensaje Validation134.</summary>
        public const string Validation134 = "El código de seguimiento no es válido.";

        /// <summary>Mensaje Validation135.</summary>
        public const string Validation135 = "La página debe estar entre 1 y 10000.";

        /// <summary>Mensaje Validation136.</summary>
        public const string Validation136 = "El tamaño de página debe estar entre 1 y 100.";

        /// <summary>Mensaje Validation137.</summary>
        public const string Validation137 = "La fecha inicial debe ser anterior a la final.";

        /// <summary>Mensaje Validation138.</summary>
        public const string Validation138 = "Indica el tipo (error, promesa o http) y el mensaje del error.";

    }
    /// <summary>Mensajes que incorporan datos específicos de la solicitud.</summary>
    public static class Dynamic
    {
        /// <summary>Indica el máximo de caracteres permitido.</summary>
        public static string MaximumCharacters(int maximum)
        {
            return $"Máximo {maximum} caracteres.";
        }

        /// <summary>Indica el máximo de días permitido para una consulta.</summary>
        public static string MaximumDays(int maximum)
        {
            return $"El rango no puede pasar de {maximum} días.";
        }

        /// <summary>Indica que no se encontró el distrito de un punto del traslado.</summary>
        public static string DistrictNotFound(string point)
        {
            return $"No encontramos el distrito del punto {point}.";
        }

        /// <summary>Indica que la serie no está configurada para el comprobante.</summary>
        public static string SeriesNotConfigured(string series)
        {
            return $"No tienes la serie {series} para este tipo de comprobante. Créala en Configuración > Series.";
        }

        /// <summary>Indica que la serie no está activa.</summary>
        public static string SeriesInactive(string series)
        {
            return $"La serie {series} está desactivada.";
        }

        /// <summary>Indica las monedas que se pueden seleccionar.</summary>
        public static string ChooseCurrency(string currencies)
        {
            return $"Elige una moneda: {currencies}.";
        }

        /// <summary>Indica el máximo de ítems por comprobante.</summary>
        public static string MaximumItems(int maximum)
        {
            return $"Un comprobante puede tener hasta {maximum} ítems.";
        }

        /// <summary>Indica que un permiso no se encuentra en el catálogo.</summary>
        public static string PermissionNotFound(string permission)
        {
            return $"El permiso «{permission}» no existe.";
        }

        /// <summary>Solicita ingresar el dato descrito.</summary>
        public static string EnterValue(string description)
        {
            return $"Escribe {description}.";
        }

        /// <summary>Indica que una serie ya existe para el tipo de comprobante.</summary>
        public static string SeriesAlreadyExists(string code, string documentType)
        {
            return $"Ya tienes la serie {code} para {documentType}.";
        }
    }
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

    /// <summary>Mensajes de validación de facturas de anticipo.</summary>
    public static class AdvanceInvoice
    {
        /// <summary>El anticipo no pertenece a la empresa o no es una factura de anticipo.</summary>
        public const string Invalid = "Uno de los anticipos no es una factura de anticipo de esta empresa.";

        /// <summary>El anticipo todavía no está aceptado.</summary>
        public static string NotAccepted(string number)
        {
            return $"El anticipo {number} todavía no fue aceptado por SUNAT.";
        }

        /// <summary>El anticipo está en otra moneda.</summary>
        public static string DifferentCurrency(string number)
        {
            return $"El anticipo {number} está en otra moneda.";
        }

        /// <summary>El anticipo ya fue descontado.</summary>
        public static string AlreadyApplied(string number)
        {
            return $"El anticipo {number} ya se descontó en otra factura.";
        }
    }
    /// <summary>Mensajes dinámicos para filtros y comprobantes.</summary>
    public static class ValidationDetails
    {
        /// <summary>Indica los orígenes admitidos.</summary>
        public static string ChooseOrigin(string allowed)
        {
            return $"Elige un origen válido: {allowed}.";
        }

        /// <summary>Indica los tipos admitidos.</summary>
        public static string ChooseType(string allowed)
        {
            return $"Elige un tipo válido: {allowed}.";
        }

        /// <summary>Indica los resultados admitidos.</summary>
        public static string ChooseResult(string allowed)
        {
            return $"Elige un resultado válido: {allowed}.";
        }

        /// <summary>Indica el plazo y la fecha mínima de emisión.</summary>
        public static string EmissionDateLimit(int days, string minimumDate)
        {
            return $"SUNAT solo acepta comprobantes con hasta {days} días de atraso: elige una fecha desde el {minimumDate}.";
        }

        /// <summary>Indica el prefijo esperado para la serie de guía.</summary>
        public static string GuideSeriesPrefix(string prefix)
        {
            return $"La serie de la guía debe tener cuatro caracteres y empezar con {prefix}.";
        }

        /// <summary>Solicita el identificador del ticket de soporte.</summary>
        public static string SupportTicket(int maximum)
        {
            return $"Indica el número de ticket (máximo {maximum} caracteres, sin comillas).";
        }
    }

    /// <summary>Mensajes de validación de comprobantes y reglas tributarias.</summary>
    public static class DomainValidation
    {
        /// <summary>Mensaje de validación Message001.</summary>
        public const string Message001 = "La boleta electrónica solo admite venta interna.";

        /// <summary>Mensaje de validación Message002.</summary>
        public const string Message002 = "La detracción, la percepción, la retención y los anticipos solo se usan en una factura electrónica.";

        /// <summary>Mensaje de validación Message003.</summary>
        public const string Message003 = "Elige el tipo de operación: venta interna, exportación, detracción o percepción.";

        /// <summary>Mensaje de validación Message004.</summary>
        public const string Message004 = "Una operación sujeta a detracción debe indicar el bien o servicio (catálogo 54).";

        /// <summary>Mensaje de validación Message005.</summary>
        public const string Message005 = "La detracción solo se usa con el tipo de operación \"Sujeta a detracción\".";

        /// <summary>Mensaje de validación Message006.</summary>
        public const string Message006 = "Indica el porcentaje de la detracción (mayor a 0 y hasta 100).";

        /// <summary>Mensaje de validación Message007.</summary>
        public const string Message007 = "Indica tu cuenta de detracciones en el Banco de la Nación (solo números y guiones).";

        /// <summary>Mensaje de validación Message008.</summary>
        public const string Message008 = "Indica el tipo de cambio: la detracción se deposita en soles.";

        /// <summary>Mensaje de validación Message009.</summary>
        public const string Message009 = "El monto de la detracción debe ser mayor a cero.";

        /// <summary>Mensaje de validación Message010.</summary>
        public const string Message010 = "Una operación sujeta a percepción debe indicar el régimen de percepción.";

        /// <summary>Mensaje de validación Message011.</summary>
        public const string Message011 = "La percepción solo se usa con el tipo de operación \"Sujeta a percepción\".";

        /// <summary>Mensaje de validación Message012.</summary>
        public const string Message012 = "Elige el régimen de percepción: venta interna (2 %), combustible (1 %) o agente de percepción (0,5 %).";

        /// <summary>Mensaje de validación Message013.</summary>
        public const string Message013 = "Una factura con percepción se emite al contado.";

        /// <summary>Mensaje de validación Message014.</summary>
        public const string Message014 = "Indica el tipo de cambio: la percepción se calcula en soles.";

        /// <summary>Mensaje de validación Message015.</summary>
        public const string Message015 = "La retención del IGV no se aplica a exportaciones ni a operaciones con detracción o percepción.";

        /// <summary>Mensaje de validación Message016.</summary>
        public const string Message016 = "La retención solo aplica si el cliente es agente de retención (con RUC).";

        /// <summary>Mensaje de validación Message017.</summary>
        public const string Message017 = "Indica el tipo de cambio para saber si la operación supera S/ 700.";

        /// <summary>Mensaje de validación Message018.</summary>
        public const string Message018 = "La retención del IGV solo se aplica a operaciones de más de S/ 700.";

        /// <summary>Mensaje de validación Message019.</summary>
        public const string Message019 = "Una factura de anticipo no puede descontar otros anticipos.";

        /// <summary>Mensaje de validación Message020.</summary>
        public const string Message020 = "Los anticipos superan lo que se está facturando: descuenta solo lo que corresponde a esta venta.";

        /// <summary>Mensaje de validación Message021.</summary>
        public const string Message021 = "Los anticipos superan el importe de la factura.";

        /// <summary>Mensaje de validación Message022.</summary>
        public const string Message022 = "Cada anticipo debe tener un importe mayor a cero.";

        /// <summary>Mensaje de validación Message023.</summary>
        public const string Message023 = "Elige un bien o servicio sujeto a detracción del catálogo 54 de SUNAT.";

        /// <summary>Mensaje de validación Message024.</summary>
        public const string Message024 = "Elige un medio de pago del catálogo 59 de SUNAT.";

        /// <summary>Mensaje de validación Message025.</summary>
        public const string Message025 = "Falta la razón social del emisor.";

        /// <summary>Mensaje de validación Message026.</summary>
        public const string Message026 = "Falta la dirección del domicilio fiscal del emisor.";

        /// <summary>Mensaje de validación Message027.</summary>
        public const string Message027 = "El ubigeo del emisor debe tener 6 dígitos.";

        /// <summary>Mensaje de validación Message028.</summary>
        public const string Message028 = "El código de establecimiento del emisor debe tener 4 dígitos (0000 para el domicilio fiscal).";

        /// <summary>Mensaje de validación Message029.</summary>
        public const string Message029 = "El número del comprobante debe estar entre 1 y 99999999.";

        /// <summary>Mensaje de validación Message030.</summary>
        public const string Message030 = "Falta la fecha de emisión.";

        /// <summary>Mensaje de validación Message031.</summary>
        public const string Message031 = "Falta el importe total en letras o supera los 200 caracteres.";

        /// <summary>Mensaje de validación Message032.</summary>
        public const string Message032 = "El nombre o razón social del cliente debe tener entre 3 y 1500 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message033.</summary>
        public const string Message033 = "En una exportación el cliente es del exterior: identifícalo con su documento tributario del país de origen, carné de extranjería o pasaporte.";

        /// <summary>Mensaje de validación Message034.</summary>
        public const string Message034 = "Una factura solo se puede emitir a un cliente con RUC. Para otros documentos emita una boleta.";

        /// <summary>Mensaje de validación Message035.</summary>
        public const string Message035 = "El DNI del cliente debe tener 8 dígitos.";

        /// <summary>Mensaje de validación Message036.</summary>
        public const string Message036 = "El número de documento del cliente debe tener entre 1 y 15 caracteres, sin espacios.";

        /// <summary>Mensaje de validación Message037.</summary>
        public const string Message037 = "El comprobante debe tener al menos un ítem.";

        /// <summary>Mensaje de validación Message038.</summary>
        public const string Message038 = "El importe total no puede ser negativo.";

        /// <summary>Mensaje de validación Message039.</summary>
        public const string Message039 = "El total de impuestos no coincide con la suma del IGV y el impuesto a las bolsas plásticas.";

        /// <summary>Mensaje de validación Message040.</summary>
        public const string Message040 = "Una factura al contado no lleva cuotas.";

        /// <summary>Mensaje de validación Message041.</summary>
        public const string Message041 = "Una factura al crédito debe tener al menos una cuota.";

        /// <summary>Mensaje de validación Message042.</summary>
        public const string Message042 = "Las cuotas deben numerarse de forma consecutiva desde 1.";

        /// <summary>Mensaje de validación Message043.</summary>
        public const string Message043 = "El monto de cada cuota debe ser mayor a cero y tener hasta 2 decimales.";

        /// <summary>Mensaje de validación Message044.</summary>
        public const string Message044 = "La fecha de vencimiento de cada cuota debe ser posterior a la fecha de emisión.";

        /// <summary>Mensaje de validación Message045.</summary>
        public const string Message045 = "Una nota debe indicar una factura electrónica o boleta electrónica válida que modifica.";

        /// <summary>Mensaje de validación Message046.</summary>
        public const string Message046 = "Elige el motivo de la nota.";

        /// <summary>Mensaje de validación Message047.</summary>
        public const string Message047 = "El sustento debe tener entre 1 y 500 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message048.</summary>
        public const string Message048 = "El motivo de la nota de crédito no es válido.";

        /// <summary>Mensaje de validación Message049.</summary>
        public const string Message049 = "El motivo de la nota de débito no es válido.";

        /// <summary>Mensaje de validación Message050.</summary>
        public const string Message050 = "El motivo 13 (penalidades) solo se admite para operaciones inafectas desde 2027.";

    }

    /// <summary>Plantillas de mensajes dinámicos de validación tributaria.</summary>
    public static class DomainTemplates
    {
        /// <summary>Etiqueta visible de un ítem numerado desde uno.</summary>
        public const string ItemLabel = "Ítem {0}";

        /// <summary>Plantilla FreeItemValue.</summary>
        public const string FreeItemValue = "{0}: en una operación gratuita el valor unitario debe ser 0 (el valor referencial va en el precio).";

        /// <summary>Plantilla PositiveItemValue.</summary>
        public const string PositiveItemValue = "{0}: el valor unitario debe ser mayor a cero.";

        /// <summary>Plantilla InstallmentsAboveTotal.</summary>
        public const string InstallmentsAboveTotal = "La suma de las cuotas ({0:0.00}) supera el importe total ({1:0.00}).";

        /// <summary>Plantilla InstallmentsAboveNet.</summary>
        public const string InstallmentsAboveNet = "La suma de las cuotas ({0:0.00}) supera el monto neto pendiente de pago ({1:0.00}), que descuenta la detracción y la retención.";


        /// <summary>Plantilla de validación Message001.</summary>
        public const string Message001 = "Ítem {0}: en una exportación todos los ítems van como \"Exportación\".";

        /// <summary>Plantilla de validación Message002.</summary>
        public const string Message002 = "Ítem {0}: \"Exportación\" solo se usa cuando el tipo de operación es una exportación.";

        /// <summary>Plantilla de validación Message003.</summary>
        public const string Message003 = "No se admite el tipo de comprobante '{0}'.";

        /// <summary>Plantilla de validación Message004.</summary>
        public const string Message004 = "El tipo de operación '{0}' no existe o no está vigente en el catálogo 51 de SUNAT.";

        /// <summary>Plantilla de validación Message005.</summary>
        public const string Message005 = "Ítem {0}: el tipo de afectación del IGV '{1}' no existe o no está vigente en el catálogo 07 de SUNAT.";

        /// <summary>Plantilla de validación Message006.</summary>
        public const string Message006 = "Ítem {0}: el código de producto SUNAT '{1}' no es válido. Debe tener 8 dígitos, existir en el catálogo 25 y no ser un código general; si no lo conoce, déjelo vacío.";

        /// <summary>Plantilla de validación Message007.</summary>
        public const string Message007 = "El RUC del emisor '{0}' no es válido.";

        /// <summary>Plantilla de validación Message008.</summary>
        public const string Message008 = "La serie '{0}' no es válida: {1}.";

        /// <summary>Plantilla de validación Message009.</summary>
        public const string Message009 = "La moneda '{0}' no está soportada. Use {1}.";

        /// <summary>Plantilla de validación Message010.</summary>
        public const string Message010 = "Una boleta por más de {0:0.00} debe identificar al cliente con su documento y su nombre.";

        /// <summary>Plantilla de validación Message011.</summary>
        public const string Message011 = "El RUC del cliente '{0}' no es válido.";

        /// <summary>Plantilla de validación Message012.</summary>
        public const string Message012 = "{0}: la descripción es obligatoria, de hasta 500 caracteres y sin saltos de línea.";

        /// <summary>Plantilla de validación Message013.</summary>
        public const string Message013 = "{0}: la cantidad debe ser mayor a cero.";

        /// <summary>Plantilla de validación Message014.</summary>
        public const string Message014 = "{0}: la unidad de medida '{1}' no es válida (por ejemplo NIU para unidades o ZZ para servicios).";

        /// <summary>Plantilla de validación Message015.</summary>
        public const string Message015 = "{0}: el tipo de afectación del IGV '{1}' no está soportado.";

        /// <summary>Plantilla de validación Message016.</summary>
        public const string Message016 = "{0}: el precio unitario debe ser mayor a cero.";

        /// <summary>Plantilla de validación Message017.</summary>
        public const string Message017 = "{0}: los importes no pueden ser negativos ni tener más de 2 decimales.";

        /// <summary>Plantilla de validación Message018.</summary>
        public const string Message018 = "{0}: una operación exonerada o inafecta no lleva IGV.";

        /// <summary>Plantilla de validación Message019.</summary>
        public const string Message019 = "{0}: el IGV ({1:0.00}) no corresponde a su valor de venta ({2:0.00}) con la tasa de {3:0.##}%.";

        /// <summary>Plantilla de validación Message020.</summary>
        public const string Message020 = "{0}: el código de producto SUNAT debe tener 8 dígitos y no ser un código general (terminado en 0000).";

        /// <summary>Plantilla de validación Message021.</summary>
        public const string Message021 = "La tasa del IGV ({0:0.##}%) no es una de las que acepta SUNAT: {1}.";

        /// <summary>Plantilla de validación Message022.</summary>
        public const string Message022 = "El IGV total ({0:0.00}) no corresponde a la base gravada ({1:0.00}) con la tasa de {2:0.##}%.";

        /// <summary>Plantilla de validación Message023.</summary>
        public const string Message023 = "El precio de venta ({0:0.00}) no coincide con el valor de venta más el IGV ({1:0.00}).";

        /// <summary>Plantilla de validación Message024.</summary>
        public const string Message024 = "El importe total ({0:0.00}) no coincide con el precio de venta ({1:0.00}) menos los anticipos ({2:0.00}).";

        /// <summary>Plantilla de validación Message025.</summary>
        public const string Message025 = "El importe total ({0:0.00}) no coincide con el valor de venta ({1:0.00}) más los impuestos ({2:0.00}).";

        /// <summary>Plantilla de validación Message026.</summary>
        public const string Message026 = "La suma del valor de venta de los ítems ({0:0.00}) menos el descuento global ({1:0.00}) no coincide con el total del comprobante ({2:0.00}).";

    }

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

    /// <summary>Mensajes de validación de guías de remisión.</summary>
    public static class GuideValidation
    {
        /// <summary>Mensaje MotiveDescription.</summary>
        public const string MotiveDescription = "Describe el motivo del traslado (hasta 100 caracteres).";

        /// <summary>Mensaje CarrierName.</summary>
        public const string CarrierName = "Indica la razón social del transportista.";

        /// <summary>Mensaje DriverFirstNames.</summary>
        public const string DriverFirstNames = "Indica los nombres del conductor.";

        /// <summary>Mensaje DriverLastNames.</summary>
        public const string DriverLastNames = "Indica los apellidos del conductor.";


        /// <summary>Mensaje de validación Message001.</summary>
        public const string Message001 = "El traslado no puede empezar antes de hoy.";

        /// <summary>Mensaje de validación Message002.</summary>
        public const string Message002 = "Elige el motivo del traslado.";

        /// <summary>Mensaje de validación Message003.</summary>
        public const string Message003 = "Las guías de importación, exportación o mercancía extranjera todavía no están disponibles. Elige otro motivo.";

        /// <summary>Mensaje de validación Message004.</summary>
        public const string Message004 = "Elige si el transporte es público o privado.";

        /// <summary>Mensaje de validación Message005.</summary>
        public const string Message005 = "Las observaciones tienen hasta 250 caracteres, sin saltos de línea.";

        /// <summary>Mensaje de validación Message006.</summary>
        public const string Message006 = "El proveedor no puede ser tu propia empresa.";

        /// <summary>Mensaje de validación Message007.</summary>
        public const string Message007 = "Indica si el flete lo paga el remitente o un tercero.";

        /// <summary>Mensaje de validación Message008.</summary>
        public const string Message008 = "Indica un RUC válido del transportista.";

        /// <summary>Mensaje de validación Message009.</summary>
        public const string Message009 = "Si tu empresa hace el traslado, elige transporte privado.";

        /// <summary>Mensaje de validación Message010.</summary>
        public const string Message010 = "Indica la placa del vehículo (6 a 8 letras o números). Ejemplo: ABC123.";

        /// <summary>Mensaje de validación Message011.</summary>
        public const string Message011 = "Elige el tipo de documento del conductor.";

        /// <summary>Mensaje de validación Message012.</summary>
        public const string Message012 = "El DNI del conductor tiene 8 dígitos.";

        /// <summary>Mensaje de validación Message013.</summary>
        public const string Message013 = "Indica el documento del conductor (hasta 15 letras o números).";

        /// <summary>Mensaje de validación Message014.</summary>
        public const string Message014 = "Indica la licencia de conducir (9 o 10 letras o números). Ejemplo: Q12345678.";

        /// <summary>Mensaje de validación Message015.</summary>
        public const string Message015 = "Agrega al menos un bien trasladado.";

        /// <summary>Mensaje de validación Message016.</summary>
        public const string Message016 = "La guía admite hasta 9999 bienes.";

        /// <summary>Mensaje de validación Message017.</summary>
        public const string Message017 = "Indica el peso bruto total de la carga (hasta 3 decimales).";

        /// <summary>Mensaje de validación Message018.</summary>
        public const string Message018 = "El peso bruto va en kilogramos (KGM) o toneladas (TNE).";

        /// <summary>Mensaje de validación Message019.</summary>
        public const string Message019 = "El registro MTC tiene hasta 20 letras o números.";

    }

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
        public const string Message003 = "Correo:MinutosVigenciaToken debe estar entre 5 y 1440.";

        /// <summary>Mensaje técnico Message004.</summary>
        public const string Message004 = "Correo:MinutosVigenciaCodigo debe estar entre 5 y 60 e IntentosCodigo entre 3 y 10.";

        /// <summary>Mensaje técnico Message005.</summary>
        public const string Message005 = "Correo:EnviosPorHora debe estar entre 2 y 20.";

        /// <summary>Mensaje técnico Message006.</summary>
        public const string Message006 = "La sección Mfa contiene valores inválidos (Emisor sin ':', MinutosDesafio 1-15, IntentosDesafio 3-10, MinutosConfiguracion 5-60, CantidadCodigosRecuperacion 5-20).";

        /// <summary>Mensaje técnico Message007.</summary>
        public const string Message007 = "La sección SeguridadCuenta contiene una política de bloqueo inválida.";

        /// <summary>Mensaje técnico Message008.</summary>
        public const string Message008 = "La semilla TOTP no es válida.";

        /// <summary>Mensaje técnico Message009.</summary>
        public const string Message009 = "CompartirComprobantes:UrlAplicacion debe ser una URL absoluta sin barra final.";

        /// <summary>Mensaje técnico Message010.</summary>
        public const string Message010 = "CompartirComprobantes:RutaComprobante debe empezar con / e incluir {token}.";

        /// <summary>Mensaje técnico Message011.</summary>
        public const string Message011 = "CompartirComprobantes:UrlWhatsApp debe ser una URL HTTPS absoluta.";

        /// <summary>Mensaje técnico Message012.</summary>
        public const string Message012 = "CompartirComprobantes:MinutosVigencia debe estar entre 5 minutos y 30 días.";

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
        public const string Message018 = "Correo:Transporte = CarpetaLocal solo se permite en Development.";

        /// <summary>Mensaje técnico Message019.</summary>
        public const string Message019 = "Configura Correo:Remitente y Correo:NombreRemitente para enviar correos.";

        /// <summary>Mensaje técnico Message020.</summary>
        public const string Message020 = "Correo:UrlAplicacion debe ser una dirección absoluta sin barra final (por ejemplo, la del frontend).";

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
        public const string Message105 = "Falta la clave de firma de los tokens (Jwt:Clave). Configúrela en Key Vault o en variables de entorno.";

        /// <summary>Mensaje técnico Message106.</summary>
        public const string Message106 = "ProteccionDatos:UrlLlaveKeyVault es obligatoria cuando las llaves se guardan en un blob.";

        /// <summary>Mensaje técnico Message107.</summary>
        public const string Message107 = "Configura ProteccionDatos:UrlBlobLlaves y UrlLlaveKeyVault (Azure) o ProteccionDatos:CarpetaLlaves: sin un lugar persistente, las llaves se pierden al reiniciar.";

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
        public const string Message122 = "ProxyInverso:LimiteSaltos debe ser 1 o más.";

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
        public const string Message128 = "Correo:RequiereConfirmacion requiere configurar un proveedor de correo que entregue los enlaces.";

    }

    /// <summary>Mensajes de respuesta HTTP.</summary>
    public static class HttpErrors
    {
        /// <summary>Mensaje HTTP Message001.</summary>
        public const string Message001 = "Revisa los datos marcados.";

        /// <summary>Mensaje HTTP Message002.</summary>
        public const string Message002 = "Por seguridad bloqueamos el acceso tras varios intentos fallidos. Espera unos minutos o recupera tu contraseña.";

        /// <summary>Mensaje HTTP Message003.</summary>
        public const string Message003 = "La recepción de transferencias aún no está disponible.";

        /// <summary>Mensaje HTTP Message004.</summary>
        public const string Message004 = "Revisa el archivo y las condiciones de la orden.";

        /// <summary>Mensaje HTTP Message005.</summary>
        public const string Message005 = "Las condiciones de la orden no tienen un formato válido.";

        /// <summary>Mensaje HTTP Message006.</summary>
        public const string Message006 = "El archivo supera el tamaño permitido.";

        /// <summary>Mensaje HTTP Message007.</summary>
        public const string Message007 = "La solicitud no viene de la aplicación. Abre la aplicación desde su dirección y vuelve a intentarlo.";

        /// <summary>Mensaje HTTP Message008.</summary>
        public const string Message008 = "Por seguridad, confirma tu contraseña para continuar.";

    }

    /// <summary>Mensajes de autenticación y sesión.</summary>
    public static class Authentication
    {
        /// <summary>Mensaje SecondFactorRequired.</summary>
        public const string SecondFactorRequired = "Continúa con la verificación en dos pasos para iniciar sesión.";

        /// <summary>Mensaje EmailInstructionsRequested.</summary>
        public const string EmailInstructionsRequested = "Si corresponde, recibirás instrucciones en el correo indicado.";

        /// <summary>Mensaje PhoneCodeRequested.</summary>
        public const string PhoneCodeRequested = "La solicitud del código de verificación fue procesada.";


        /// <summary>Ese correo ya tiene una cuenta. Inicia sesión o recupera tu contraseña.</summary>
        public const string EmailAlreadyRegistered = "Ese correo ya tiene una cuenta. Inicia sesión o recupera tu contraseña.";

        /// <summary>El correo o la contraseña no son correctos.</summary>
        public const string InvalidCredentials = "El correo o la contraseña no son correctos.";

        /// <summary>Confirma tu correo antes de iniciar sesión. Revisa tu bandeja de entrada o pide un código.</summary>
        public const string EmailUnconfirmed = "Confirma tu correo antes de iniciar sesión. Revisa tu bandeja de entrada o pide un código.";

        /// <summary>No pudimos enviar el código a tu celular. Usa tu aplicación o un código de recuperación.</summary>
        public const string PhoneBackupUnavailable = "No pudimos enviar el código a tu celular. Usa tu aplicación o un código de recuperación.";

        /// <summary>Esta cuenta está desactivada. Comunícate con soporte.</summary>
        public const string AccountInactive = "Esta cuenta está desactivada. Comunícate con soporte.";

        /// <summary>No tienes acceso a esa empresa.</summary>
        public const string CompanyAccessDenied = "No tienes acceso a esa empresa.";

        /// <summary>El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.</summary>
        public const string InvalidSecondFactor = "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.";

        /// <summary>Tu sesión venció. Vuelve a iniciar sesión.</summary>
        public const string SessionExpired = "Tu sesión venció. Vuelve a iniciar sesión.";

        /// <summary>Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.</summary>
        public const string SessionReplaced = "Tu sesión se cerró porque se inició sesión con tu cuenta en otro navegador o dispositivo. Si no fuiste tú, cambia tu contraseña.";

        /// <summary>Indica el tiempo de bloqueo de la cuenta.</summary>
        public static string AccountLocked(int minutes)
        {
            return $"Por seguridad bloqueamos el acceso tras varios intentos fallidos. Vuelve a intentarlo en {minutes} minutos o recupera tu contraseña.";
        }
    }
    /// <summary>Textos de las alertas del panel.</summary>
    public static class DashboardAlerts
    {
        /// <summary>Título de alerta por comprobantes rechazados.</summary>
        public const string RejectedTitle = "Comprobantes rechazados";

        /// <summary>Título de alerta por envíos pendientes.</summary>
        public const string PendingTitle = "Envíos pendientes";

        /// <summary>Título de alerta por vencimiento del certificado.</summary>
        public const string CertificateTitle = "Certificado próximo a vencer";

        /// <summary>Indica la cantidad de comprobantes rechazados.</summary>
        public static string Rejected(int count)
        {
            return $"Tienes {count} comprobante(s) rechazado(s) que requieren revisión.";
        }

        /// <summary>Indica la cantidad de comprobantes pendientes de SUNAT.</summary>
        public static string Pending(int count)
        {
            return $"Hay {count} comprobante(s) esperando respuesta o reintento de SUNAT.";
        }

        /// <summary>Indica cuántos días restan de vigencia del certificado.</summary>
        public static string CertificateExpires(int days)
        {
            return $"Tu certificado digital vence en {days} día(s). Renuévalo para no interrumpir la emisión.";
        }
    }

    /// <summary>Mensajes compartidos entre operaciones de negocio.</summary>
    public static class SharedErrors
    {
        /// <summary>El código de autenticación no es válido; revisar también la hora.</summary>
        public const string AuthenticatorCodeInvalidClock = "El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación. Revisa también que la hora de tu teléfono sea automática.";

        /// <summary>No encontramos tu usuario. Vuelve a iniciar sesión.</summary>
        public const string UserNotFound = "No encontramos tu usuario. Vuelve a iniciar sesión.";

        /// <summary>No encontramos la guía de remisión.</summary>
        public const string GuideNotFound = "No encontramos la guía de remisión.";

        /// <summary>No encontramos el comprobante.</summary>
        public const string DocumentNotFound = "No encontramos el comprobante.";

        /// <summary>El operador no está disponible.</summary>
        public const string OperatorUnavailable = "El operador no está disponible.";

        /// <summary>No encontramos la cuenta de la empresa activa.</summary>
        public const string AccountNotFound = "No encontramos la cuenta de la empresa activa.";

        /// <summary>Solo el propietario puede administrar la renovación.</summary>
        public const string RenewalOwnerRequired = "Solo el propietario puede administrar la renovación.";

        /// <summary>Solo el propietario puede administrar las tarjetas de la cuenta.</summary>
        public const string PaymentCardOwnerRequired = "Solo el propietario puede administrar las tarjetas de la cuenta.";

        /// <summary>Tu acceso ya no permite administrar usuarios de esta empresa.</summary>
        public const string UserAdministrationDenied = "Tu acceso ya no permite administrar usuarios de esta empresa.";

        /// <summary>El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.</summary>
        public const string VerificationCodeExpired = "El código no es correcto o ya venció. Pide uno nuevo si lo necesitas.";

        /// <summary>El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación.</summary>
        public const string AuthenticatorCodeInvalid = "El código no es correcto o ya se usó. Escribe el que muestra ahora tu aplicación.";
    }
    /// <summary>Mensajes comunes de acceso y solicitudes públicas.</summary>
    public static class PublicApi
    {
        /// <summary>El enlace compartido no está disponible.</summary>
        public const string SharedDocumentUnavailable = "El enlace del comprobante no está disponible o ha vencido.";

        /// <summary>Se necesita una credencial válida.</summary>
        public const string AuthenticationRequired = "Inicia sesión o proporciona una credencial válida.";

        /// <summary>La credencial no autoriza la operación.</summary>
        public const string PermissionDenied = "No tienes permiso para realizar esta operación.";

        /// <summary>Se necesita una clave de idempotencia para emitir un comprobante.</summary>
        public const string DocumentIdempotencyRequired = "Proporciona una clave única para identificar esta emisión y sus reintentos.";

        /// <summary>Se necesita una clave de idempotencia para emitir una guía.</summary>
        public const string GuideIdempotencyRequired = "Proporciona una clave única para identificar esta guía y sus reintentos.";

        /// <summary>Indica que el catálogo SUNAT solicitado no existe.</summary>
        public static string SunatCatalogNotFound(string number)
        {
            return $"No existe el catálogo SUNAT N.° {number}.";
        }
    }

    /// <summary>Mensajes de éxito específicos de las operaciones.</summary>
    public static class Operations
    {
        /// <summary>Empresas consultadas correctamente.</summary>
        public const string CompaniesListed = "Empresas consultadas correctamente.";

        /// <summary>Datos de la empresa consultados correctamente.</summary>
        public const string CompanyRetrieved = "Datos de la empresa consultados correctamente.";

        /// <summary>Empresa registrada correctamente.</summary>
        public const string CompanyCreated = "Empresa registrada correctamente.";

        /// <summary>Datos de la empresa actualizados correctamente.</summary>
        public const string CompanyUpdated = "Datos de la empresa actualizados correctamente.";

        /// <summary>Documento consultado correctamente.</summary>
        public const string DocumentQueried = "Documento consultado correctamente.";

        /// <summary>Clientes consultados correctamente.</summary>
        public const string CustomersListed = "Clientes consultados correctamente.";

        /// <summary>Cliente consultado correctamente.</summary>
        public const string CustomerRetrieved = "Cliente consultado correctamente.";

        /// <summary>Cliente registrado correctamente.</summary>
        public const string CustomerCreated = "Cliente registrado correctamente.";

        /// <summary>Cliente actualizado correctamente.</summary>
        public const string CustomerUpdated = "Cliente actualizado correctamente.";

        /// <summary>Estado del cliente actualizado correctamente.</summary>
        public const string CustomerStatusUpdated = "Estado del cliente actualizado correctamente.";

        /// <summary>Productos consultados correctamente.</summary>
        public const string ProductsListed = "Productos consultados correctamente.";

        /// <summary>Producto consultado correctamente.</summary>
        public const string ProductRetrieved = "Producto consultado correctamente.";

        /// <summary>Producto registrado correctamente.</summary>
        public const string ProductCreated = "Producto registrado correctamente.";

        /// <summary>Producto actualizado correctamente.</summary>
        public const string ProductUpdated = "Producto actualizado correctamente.";

        /// <summary>Estado del producto actualizado correctamente.</summary>
        public const string ProductStatusUpdated = "Estado del producto actualizado correctamente.";

        /// <summary>Series consultadas correctamente.</summary>
        public const string SeriesListed = "Series consultadas correctamente.";

        /// <summary>Serie registrada correctamente.</summary>
        public const string SeriesCreated = "Serie registrada correctamente.";

        /// <summary>Estado de la serie actualizado correctamente.</summary>
        public const string SeriesStatusUpdated = "Estado de la serie actualizado correctamente.";

        /// <summary>Tipos de documento consultados correctamente.</summary>
        public const string DocumentTypesListed = "Tipos de documento consultados correctamente.";

        /// <summary>Eventos disponibles consultados correctamente.</summary>
        public const string WebhookEventsListed = "Eventos disponibles consultados correctamente.";

        /// <summary>Entregas del webhook consultadas correctamente.</summary>
        public const string WebhookDeliveriesListed = "Entregas del webhook consultadas correctamente.";

        /// <summary>Webhooks consultados correctamente.</summary>
        public const string WebhooksListed = "Webhooks consultados correctamente.";

        /// <summary>Webhook registrado correctamente.</summary>
        public const string WebhookCreated = "Webhook registrado correctamente.";

        /// <summary>Webhook actualizado correctamente.</summary>
        public const string WebhookUpdated = "Webhook actualizado correctamente.";

        /// <summary>Secreto del webhook regenerado correctamente.</summary>
        public const string WebhookSecretRegenerated = "Secreto del webhook regenerado correctamente.";

        /// <summary>Empresa seleccionada correctamente.</summary>
        public const string CompanyChanged = "Empresa seleccionada correctamente.";
    }

    /// <summary>Plantillas de registro técnico; conservar los nombres de las propiedades estructuradas.</summary>
    public static class TechnicalLogs
    {
        /// <summary>Plantilla de registro Message001.</summary>
        public const string Message001 = "Usuario {UsuarioId} registrado";

        /// <summary>Plantilla de registro Message002.</summary>
        public const string Message002 = "Usuario {UsuarioId} alcanzó el límite de correos por hora";

        /// <summary>Plantilla de registro Message003.</summary>
        public const string Message003 = "Usuario {UsuarioId} bloqueado por intentos fallidos";

        /// <summary>Plantilla de registro Message004.</summary>
        public const string Message004 = "Usuario {UsuarioId} inició sesión con un código de recuperación";

        /// <summary>Plantilla de registro Message005.</summary>
        public const string Message005 = "Se reutilizó un token de refresco revocado del usuario {UsuarioId}: se cierran todas sus sesiones";

        /// <summary>Plantilla de registro Message006.</summary>
        public const string Message006 = "No se pudo enviar el aviso de seguridad {Tipo} del usuario {UsuarioId}";

        /// <summary>Plantilla de registro Message007.</summary>
        public const string Message007 = "Usuario {UsuarioId} activó la verificación en dos pasos";

        /// <summary>Plantilla de registro Message008.</summary>
        public const string Message008 = "Usuario {UsuarioId} generó nuevos códigos de recuperación";

        /// <summary>Plantilla de registro Message009.</summary>
        public const string Message009 = "Usuario {UsuarioId} desactivó la verificación en dos pasos";

        /// <summary>Plantilla de registro Message010.</summary>
        public const string Message010 = "No se pudo guardar el XML de {Archivo}; se generará de nuevo al enviarlo.";

        /// <summary>Plantilla de registro Message011.</summary>
        public const string Message011 = "El comprobante {Comprobante} ya lo está enviando otro proceso.";

        /// <summary>Plantilla de registro Message012.</summary>
        public const string Message012 = "No se pudo guardar el CDR de {Archivo}.";

        /// <summary>Plantilla de registro Message013.</summary>
        public const string Message013 = "Comprobante {Archivo}: {Resultado} {Codigo} en {Duracion} ms.";

        /// <summary>Plantilla de registro Message014.</summary>
        public const string Message014 = "No se encontró el XML de {Archivo}; se vuelve a generar.";

        /// <summary>Plantilla de registro Message015.</summary>
        public const string Message015 = "No se pudo guardar la respuesta de SUNAT del comprobante {Comprobante}: otro proceso lo modificó.";

        /// <summary>Plantilla de registro Message016.</summary>
        public const string Message016 = "Lote de empresa {Empresa} sin credenciales SUNAT.";

        /// <summary>Plantilla de registro Message017.</summary>
        public const string Message017 = "No se pudo enviar la alerta de certificado de la empresa {EmpresaId}";

        /// <summary>Plantilla de registro Message018.</summary>
        public const string Message018 = "Falló entrega webhook {Entrega}.";

        /// <summary>Plantilla de registro Message019.</summary>
        public const string Message019 = "La consulta de documentos respondió HTTP {Estado}.";

        /// <summary>Plantilla de registro Message020.</summary>
        public const string Message020 = "No se pudo consultar el documento en el servicio externo.";

        /// <summary>Plantilla de registro Message021.</summary>
        public const string Message021 = "Correo de desarrollo ({Plantilla}) guardado en {Carpeta}";

        /// <summary>Plantilla de registro Message022.</summary>
        public const string Message022 = "No se entregó un correo ({Plantilla}) porque no hay proveedor configurado.";

        /// <summary>Plantilla de registro Message023.</summary>
        public const string Message023 = "Catálogos SUNAT: se agregaron {Catalogos} catálogos, {Items} códigos, {Productos} códigos de producto y {Ubigeos} ubigeos.";

        /// <summary>Plantilla de registro Message024.</summary>
        public const string Message024 = "No se pudieron guardar {Cantidad} evento(s) técnico(s) ({Tipo}); se descartan.";

        /// <summary>Plantilla de registro Message025.</summary>
        public const string Message025 = "No se configuraron las credenciales SUNAT beta en el proveedor seguro de configuración.";

        /// <summary>Plantilla de registro Message026.</summary>
        public const string Message026 = "La empresa {EmpresaId} no tiene un certificado RSA vigente para firmar.";

        /// <summary>Plantilla de registro Message027.</summary>
        public const string Message027 = "Se usa un certificado autofirmado para firmar en beta los comprobantes del RUC {Ruc}.";

        /// <summary>Plantilla de registro Message028.</summary>
        public const string Message028 = "No se envió el código de verificación ({Canal}) porque no hay proveedor configurado.";

        /// <summary>Plantilla de registro Message029.</summary>
        public const string Message029 = "SUNAT respondió HTTP {Estado} a {Operacion}.";

        /// <summary>Plantilla de registro Message030.</summary>
        public const string Message030 = "SUNAT respondió a {Operacion} con la falla {Codigo}: {Mensaje}";

        /// <summary>Plantilla de registro Message031.</summary>
        public const string Message031 = "SUNAT no respondió a {Operacion} en {Segundos} s.";

        /// <summary>Plantilla de registro Message032.</summary>
        public const string Message032 = "No se pudo conectar con SUNAT para {Operacion}.";

        /// <summary>Plantilla de registro Message033.</summary>
        public const string Message033 = "No se pudo leer el CDR de {Archivo}.";

        /// <summary>Plantilla de registro Message034.</summary>
        public const string Message034 = "La base de datos no está al día. Migraciones pendientes: {Migraciones}. Ejecuta: dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI";

        /// <summary>Plantilla de registro Message035.</summary>
        public const string Message035 = "No se pudo revisar si la base de datos tiene las migraciones al día.";

        /// <summary>Plantilla de registro Message036.</summary>
        public const string Message036 = "No se pudieron cargar los catálogos SUNAT. ¿Se aplicó la migración (dotnet ef database update)?";

        /// <summary>Plantilla de registro Message037.</summary>
        public const string Message037 = "Error no controlado {Tipo} en solicitud {Method}. Seguimiento: {TraceId}";

        /// <summary>Plantilla de registro Message038.</summary>
        public const string Message038 = "No se pudo auditar un acceso denegado ({Tipo}). Seguimiento: {TraceId}";

        /// <summary>Plantilla de registro Message039.</summary>
        public const string Message039 = "Jwt:Clave no está configurada: se usa una clave temporal. Las sesiones se cierran al reiniciar la API (ver README).";

        /// <summary>Plantilla de registro Message040.</summary>
        public const string Message040 = "AlertasCorreoJob: {Cantidad} alerta(s) enviada(s).";

        /// <summary>Plantilla de registro Message041.</summary>
        public const string Message041 = "AlertasCorreoJob: error al revisar las alertas.";

        /// <summary>Plantilla de registro Message042.</summary>
        public const string Message042 = "GuiasRemisionJob: error al procesar GRE pendientes.";

        /// <summary>Plantilla de registro Message043.</summary>
        public const string Message043 = "La configuración del proceso de renovación de prueba no es válida.";

        /// <summary>Plantilla de registro Message044.</summary>
        public const string Message044 = "Renovaciones de prueba: {Evaluadas} evaluadas, {Verificadas} verificadas, {Pendientes} pendientes y {Errores} errores.";

        /// <summary>Plantilla de registro Message045.</summary>
        public const string Message045 = "No se pudo completar el recorrido de renovaciones de prueba.";

        /// <summary>Plantilla de registro Message046.</summary>
        public const string Message046 = "SunatDispatchJob iniciado (cada {Intervalo}).";

        /// <summary>Plantilla de registro Message047.</summary>
        public const string Message047 = "SunatDispatchJob: error al procesar los envíos pendientes.";

        /// <summary>Plantilla de registro Message048.</summary>
        public const string Message048 = "SunatDispatchJob: {Cantidad} comprobante(s) por enviar.";

        /// <summary>Plantilla de registro Message049.</summary>
        public const string Message049 = "SunatDispatchJob: no se pudo enviar el comprobante {Comprobante}.";

        /// <summary>Plantilla de registro Message050.</summary>
        public const string Message050 = "WebhooksJob: error al procesar entregas.";

    }

    /// <summary>Mensajes de validación de empresa y usuario.</summary>
    public static class CompanyValidation
    {
        /// <summary>El RUC no es válido: revisa los dígitos.</summary>
        public const string InvalidRucChecksum = "El RUC no es válido: revisa los dígitos.";

        /// <summary>El RUC debe tener 11 dígitos.</summary>
        public const string InvalidRucLength = "El RUC debe tener 11 dígitos.";

        /// <summary>Ese correo aún no tiene cuenta: escribe sus nombres.</summary>
        public const string UnregisteredUserNamesRequired = "Ese correo aún no tiene cuenta: escribe sus nombres.";
    }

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
        public const string Message014 = "La clave Jwt:Clave debe tener al menos {0} caracteres.";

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

    }

    /// <summary>Mensajes de disponibilidad y validación adicionales.</summary>
    public static class Availability
    {
        /// <summary>Mensaje PlanConsultationFailed.</summary>
        public const string PlanConsultationFailed = "No se puede consultar ese plan.";

        /// <summary>Mensaje RenewalConsultationFailed.</summary>
        public const string RenewalConsultationFailed = "No se pudo consultar la renovación.";


        /// <summary>Mensaje GuideXmlUnavailable.</summary>
        public const string GuideXmlUnavailable = "Esta guía todavía no tiene XML firmado.";

        /// <summary>Mensaje GuideCdrUnavailable.</summary>
        public const string GuideCdrUnavailable = "SUNAT todavía no entregó el CDR de esta guía.";

        /// <summary>Mensaje DocumentXmlUnavailable.</summary>
        public const string DocumentXmlUnavailable = "Este comprobante todavía no tiene XML.";

        /// <summary>Mensaje DocumentCdrUnavailable.</summary>
        public const string DocumentCdrUnavailable = "SUNAT todavía no ha entregado la constancia de este comprobante.";

        /// <summary>Mensaje SunatCredentialsRequired.</summary>
        public const string SunatCredentialsRequired = "Falta configurar el certificado digital y el usuario SOL de la empresa.";

        /// <summary>Mensaje RenewalCalculationFailed.</summary>
        public const string RenewalCalculationFailed = "No se pudo calcular la renovación.";

        /// <summary>Mensaje PlanUnavailable.</summary>
        public const string PlanUnavailable = "No se puede contratar el plan solicitado.";

        /// <summary>Mensaje InvalidSeriesFormat.</summary>
        public const string InvalidSeriesFormat = "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.";

        /// <summary>Mensaje CheckAuthenticatorClock.</summary>
        public const string CheckAuthenticatorClock = " Revisa también que la hora de tu teléfono sea automática.";
    }

    /// <summary>Mensajes de CustomerValidation.</summary>
    public static class CustomerValidation
    {
        /// <summary>Mensaje InvalidRuc.</summary>
        public const string InvalidRuc = "El RUC no es válido: revisa los dígitos.";

        /// <summary>Mensaje RucLength.</summary>
        public const string RucLength = "El RUC debe tener 11 dígitos.";

        /// <summary>Mensaje DniLength.</summary>
        public const string DniLength = "El DNI debe tener 8 dígitos.";

        /// <summary>Mensaje DocumentCharacters.</summary>
        public const string DocumentCharacters = "Escribe hasta 12 letras o números.";

    }

    /// <summary>Mensajes de SecurityActivity.</summary>
    public static class SecurityActivity
    {
        /// <summary>Mensaje SignedIn.</summary>
        public const string SignedIn = "Iniciaste sesión";

        /// <summary>Mensaje NewDevice.</summary>
        public const string NewDevice = "Iniciaste sesión desde un navegador o equipo nuevo";

        /// <summary>Mensaje IncorrectCode.</summary>
        public const string IncorrectCode = "Código de verificación incorrecto al iniciar sesión";

        /// <summary>Mensaje IncorrectCredential.</summary>
        public const string IncorrectCredential = "Contraseña incorrecta al iniciar sesión";

        /// <summary>Mensaje AccountLocked.</summary>
        public const string AccountLocked = "Tu cuenta se bloqueó por intentos fallidos";

        /// <summary>Mensaje CredentialChanged.</summary>
        public const string CredentialChanged = "Cambiaste tu contraseña";

        /// <summary>Mensaje EmailConfirmed.</summary>
        public const string EmailConfirmed = "Confirmaste tu correo";

        /// <summary>Mensaje MfaEnabled.</summary>
        public const string MfaEnabled = "Activaste la verificación en dos pasos";

        /// <summary>Mensaje MfaDisabled.</summary>
        public const string MfaDisabled = "Desactivaste la verificación en dos pasos";

        /// <summary>Mensaje RecoveryCodesCreated.</summary>
        public const string RecoveryCodesCreated = "Generaste códigos de recuperación nuevos";

        /// <summary>Mensaje Reauthenticated.</summary>
        public const string Reauthenticated = "Confirmaste tu contraseña para una acción protegida";

        /// <summary>Mensaje PhoneVerified.</summary>
        public const string PhoneVerified = "Verificaste tu celular";

        /// <summary>Mensaje AccessRestored.</summary>
        public const string AccessRestored = "Se restableció el acceso a tu cuenta";

        /// <summary>Mensaje SecurityChange.</summary>
        public const string SecurityChange = "Cambio de seguridad en tu cuenta";

    }

    /// <summary>Mensajes de integraciones y proveedores.</summary>
    public static class ProviderMessages
    {
        /// <summary>Mensaje DocumentAccepted.</summary>
        public const string DocumentAccepted = "SUNAT aceptó el comprobante. Ya es válido y puedes entregarlo a tu cliente.";

        /// <summary>Mensaje GuideRejected.</summary>
        public const string GuideRejected = "SUNAT rechazó la GRE.";

        /// <summary>Mensaje NoErrorDetail.</summary>
        public const string NoErrorDetail = "SUNAT respondió con un error sin detalle.";

        /// <summary>Mensaje AdditionalAuthentication.</summary>
        public const string AdditionalAuthentication = "El proveedor requiere un flujo adicional de autenticación 3DS o devolvió un cargo incompleto.";

        /// <summary>Mensaje IncompleteCharge.</summary>
        public const string IncompleteCharge = "Culqi devolvió un cargo incompleto o incompatible.";

        /// <summary>Mensaje NotAvailable.</summary>
        public const string NotAvailable = "No disponible";

    }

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

    /// <summary>Plantillas de mensajes de SUNAT.</summary>
    public static class SunatTemplates
    {
        /// <summary>Plantilla AcceptedWithObservations.</summary>
        public const string AcceptedWithObservations = "SUNAT aceptó el comprobante con {0} observación(es). Es válido y puedes entregarlo; revisa las observaciones para evitarlas en los próximos.";

        /// <summary>Plantilla HttpError.</summary>
        public const string HttpError = "SUNAT devolvió el error HTTP {0}.";

        /// <summary>Plantilla UnknownCode.</summary>
        public const string UnknownCode = "SUNAT respondió con el código {0}.";

        /// <summary>Plantilla CodeDescription.</summary>
        public const string CodeDescription = "SUNAT: {0} (código {1}).";

    }

    /// <summary>Mensajes EmailContent.</summary>
    public static class EmailContent
    {
        /// <summary>Texto del enlace para revisar una alerta.</summary>
        public const string Review = "Revisar";

        /// <summary>Mensaje RecoveryPurpose.</summary>
        public const string RecoveryPurpose = "crear una contraseña nueva";

        /// <summary>Mensaje ConfirmationPurpose.</summary>
        public const string ConfirmationPurpose = "confirmar tu correo";

        /// <summary>Mensaje OtherPurpose.</summary>
        public const string OtherPurpose = "continuar";


        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "Confirma tu correo";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Confirma tu correo para proteger tu cuenta.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "Crea una contraseña nueva";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "Recupera el acceso a tu cuenta.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "Tu código de verificación";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "Activaste la verificación en dos pasos";

        /// <summary>Mensaje Message007.</summary>
        public const string Message007 = "Desde ahora, al iniciar sesión te pediremos también el código de tu aplicación de autenticación.";

        /// <summary>Mensaje Message008.</summary>
        public const string Message008 = "Desactivaste la verificación en dos pasos";

        /// <summary>Mensaje Message009.</summary>
        public const string Message009 = "Tu cuenta quedó protegida solo con la contraseña. Te recomendamos volver a activarla.";

        /// <summary>Mensaje Message010.</summary>
        public const string Message010 = "Generaste códigos de recuperación nuevos";

        /// <summary>Mensaje Message011.</summary>
        public const string Message011 = "Los códigos de recuperación anteriores dejaron de funcionar.";

        /// <summary>Mensaje Message012.</summary>
        public const string Message012 = "Tu contraseña cambió";

        /// <summary>Mensaje Message013.</summary>
        public const string Message013 = "La contraseña de tu cuenta se cambió y se cerraron las sesiones abiertas.";

        /// <summary>Mensaje Message014.</summary>
        public const string Message014 = "Bloqueamos tu cuenta por un momento";

        /// <summary>Mensaje Message015.</summary>
        public const string Message015 = "Hubo varios intentos fallidos de iniciar sesión, así que bloqueamos tu cuenta temporalmente para protegerla.";

        /// <summary>Mensaje Message016.</summary>
        public const string Message016 = "Nuevo inicio de sesión";

        /// <summary>Mensaje Message017.</summary>
        public const string Message017 = "Se inició sesión en tu cuenta desde un navegador o equipo que no habías usado antes.";

        /// <summary>Mensaje Message018.</summary>
        public const string Message018 = "Verificaste tu celular";

        /// <summary>Mensaje Message019.</summary>
        public const string Message019 = "Tu celular quedó verificado como respaldo de tu cuenta.";

        /// <summary>Mensaje Message020.</summary>
        public const string Message020 = "Se restableció el acceso a tu cuenta";

        /// <summary>Mensaje Message021.</summary>
        public const string Message021 = "Se generó una contraseña temporal nueva para tu cuenta y se cerraron tus sesiones. Si tenías verificación en dos pasos, quedó desactivada.";

        /// <summary>Mensaje Message022.</summary>
        public const string Message022 = "Confirmaste tu correo";

        /// <summary>Mensaje Message023.</summary>
        public const string Message023 = "Tu correo quedó confirmado: por ahí te llegarán los avisos y la ayuda para recuperar tu cuenta.";

        /// <summary>Mensaje Message024.</summary>
        public const string Message024 = "Cambio de seguridad en tu cuenta";

        /// <summary>Mensaje Message025.</summary>
        public const string Message025 = "Hubo un cambio de seguridad en tu cuenta.";

    }

    /// <summary>Mensajes AccessMessages.</summary>
    public static class AccessMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "La API key no tiene un formato válido.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "La API key no es válida o ya venció.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "La API key debe estar limitada a una empresa.";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "La integración no está habilitada para la empresa o su ambiente actual.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "La integración dejó de estar disponible.";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "Tu perfil no tiene permiso para hacer esto. Pídeselo al administrador de la empresa.";

    }

    /// <summary>Mensajes SupportMessages.</summary>
    public static class SupportMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "Uso: soporte inicializar-plataforma --usuario <id-publico> --ticket <referencia> --operador <identificador>";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Administrador inicial de plataforma asignado. La operación quedó auditada.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "Uso: soporte restablecer-acceso --correo <correo> --ticket <referencia>";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "Acceso restablecido. Entrega esta contraseña temporal por un canal seguro (se pedirá cambiarla al entrar):";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "La verificación en dos pasos quedó desactivada: recomiéndale volver a activarla.";

    }

    /// <summary>Mensajes DocumentMessages.</summary>
    public static class DocumentMessages
    {
        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "La clave de idempotencia ya corresponde a una solicitud diferente.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "El comprobante se está enviando en este momento. Espera unos segundos.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "SUNAT rechazó este comprobante: no se puede reenviar. Emite uno nuevo con los datos corregidos.";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "SUNAT ya recibió este comprobante: no hace falta reenviarlo.";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "Comprobante electrónico";

    }

    /// <summary>Mensajes adicionales para operaciones comerciales.</summary>
    public static class AdditionalMessages
    {
        /// <summary>Mensaje MissingSunatCredentials.</summary>
        public const string MissingSunatCredentials = "Falta configurar el certificado digital y el usuario SOL de la empresa para enviar a SUNAT.";

        /// <summary>Mensaje RetriesExhausted.</summary>
        public const string RetriesExhausted = "{0} Se agotaron los reintentos automáticos: usa \"Reenviar\" cuando SUNAT esté disponible.";

        /// <summary>Mensaje TaxStatus.</summary>
        public const string TaxStatus = "estado {0}";

        /// <summary>Mensaje TaxCondition.</summary>
        public const string TaxCondition = "condición {0}";

        /// <summary>Mensaje RucWarning.</summary>
        public const string RucWarning = "Según SUNAT, este RUC está con {0}.";

        /// <summary>Mensaje CreditNoteExceeds.</summary>
        public const string CreditNoteExceeds = "La nota de crédito no puede superar el {0} ({1:0.00}) del comprobante que modifica.";

    }

    /// <summary>Mensajes de SeriesLabels.</summary>
    public static class SeriesLabels
    {
        /// <summary>Formato de las series de guías.</summary>
        public const string GuideFormat = "La serie de una {0} tiene 4 caracteres y empieza con {1}. Ejemplo: {1}001.";

        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "Factura electrónica";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Boleta electrónica";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "Nota de crédito electrónica";

        /// <summary>Mensaje Message004.</summary>
        public const string Message004 = "Nota de débito electrónica";

        /// <summary>Mensaje Message005.</summary>
        public const string Message005 = "Guía de remisión remitente electrónica";

        /// <summary>Mensaje Message006.</summary>
        public const string Message006 = "Guía de remisión transportista electrónica";

        /// <summary>Mensaje Message007.</summary>
        public const string Message007 = "guía de remisión remitente";

        /// <summary>Mensaje Message008.</summary>
        public const string Message008 = "guía de remisión transportista";

        /// <summary>Mensaje Message009.</summary>
        public const string Message009 = "La serie de una factura empieza con F. Ejemplo: F001.";

        /// <summary>Mensaje Message010.</summary>
        public const string Message010 = "La serie de una boleta empieza con B. Ejemplo: B001.";

        /// <summary>Mensaje Message011.</summary>
        public const string Message011 = "La serie de una nota empieza con F o B, según el documento que modifica. Ejemplo: F001.";

    }

    /// <summary>Mensajes de ControllerValidation.</summary>
    public static class ControllerValidation
    {
        /// <summary>Mensaje de contraseña incorrecta.</summary>
        public const string Message004 = "La contraseña no es correcta.";

        /// <summary>Mensaje Message001.</summary>
        public const string Message001 = "El código no es correcto. Escribe el que muestra ahora tu aplicación o usa un código de recuperación.";

        /// <summary>Mensaje Message002.</summary>
        public const string Message002 = "Selecciona la cuenta de destino de la transferencia.";

        /// <summary>Mensaje Message003.</summary>
        public const string Message003 = "No encontramos la empresa activa. Vuelve a elegirla.";

    }

    /// <summary>Plantillas de SoapTemplates.</summary>
    public static class SoapTemplates
    {
        /// <summary>Plantilla InvalidXml.</summary>
        public const string InvalidXml = "SUNAT respondió algo que no es XML: {0}";

        /// <summary>Plantilla MissingResponse.</summary>
        public const string MissingResponse = "La respuesta de SUNAT no trae {0}Response.";

        /// <summary>Plantilla HttpError.</summary>
        public const string HttpError = "SUNAT respondió HTTP {0}: {1}";

        /// <summary>Plantilla Timeout.</summary>
        public const string Timeout = "SUNAT no respondió en {0} segundos.";

        /// <summary>Plantilla ConnectionFailed.</summary>
        public const string ConnectionFailed = "No se pudo conectar con SUNAT: {0}";

    }

    /// <summary>Plantillas de EmailTemplates.</summary>
    public static class EmailTemplates
    {
        /// <summary>Plantilla CodeExpiration.</summary>
        public const string CodeExpiration = "Tu código vence en {0} minutos.";

        /// <summary>Plantilla SupportText.</summary>
        public const string SupportText = " ¿Necesitas ayuda? Escríbenos a {0}.";

    }

    /// <summary>Mensajes de operaciones de comprobantes y guías.</summary>
    public static class DocumentOperations
    {
        /// <summary>Mensaje DocumentProcessed.</summary>
        public const string DocumentProcessed = "Operación del comprobante procesada. Revisa su estado en SUNAT.";

        /// <summary>Mensaje DocumentsListed.</summary>
        public const string DocumentsListed = "Comprobantes consultados correctamente.";

        /// <summary>Mensaje AdvancesListed.</summary>
        public const string AdvancesListed = "Anticipos consultados correctamente.";

        /// <summary>Mensaje DocumentRetrieved.</summary>
        public const string DocumentRetrieved = "Comprobante consultado correctamente.";

        /// <summary>Mensaje NotesListed.</summary>
        public const string NotesListed = "Notas del comprobante consultadas correctamente.";

        /// <summary>Mensaje ResendProcessed.</summary>
        public const string ResendProcessed = "Reenvío procesado. Revisa el estado del comprobante en SUNAT.";

        /// <summary>Mensaje CancellationRequested.</summary>
        public const string CancellationRequested = "Solicitud de anulación del comprobante registrada correctamente.";

        /// <summary>Mensaje GuideCreated.</summary>
        public const string GuideCreated = "Guía de remisión registrada correctamente.";

        /// <summary>Mensaje GuidesListed.</summary>
        public const string GuidesListed = "Guías de remisión consultadas correctamente.";

        /// <summary>Mensaje GuideRetrieved.</summary>
        public const string GuideRetrieved = "Guía de remisión consultada correctamente.";

        /// <summary>Mensaje GuideProcessed.</summary>
        public const string GuideProcessed = "Operación de la guía procesada. Revisa su estado en SUNAT.";

        /// <summary>Mensaje ShareLinkCreated.</summary>
        public const string ShareLinkCreated = "Enlace para compartir creado correctamente.";

        /// <summary>Mensaje EmailRequestProcessed.</summary>
        public const string EmailRequestProcessed = "Solicitud de envío por correo procesada.";

    }

    /// <summary>Mensajes de notificaciones por correo.</summary>
    public static class NotificationEmail
    {
        /// <summary>Mensaje CertificateTitle.</summary>
        public const string CertificateTitle = "Tu certificado digital está por vencer";

        /// <summary>Mensaje Day.</summary>
        public const string Day = "día";

        /// <summary>Mensaje Days.</summary>
        public const string Days = "días";

        /// <summary>Mensaje CertificateExpiresToday.</summary>
        public const string CertificateExpiresToday = "El certificado digital de {0} vence hoy. Sube el nuevo para no interrumpir la emisión de comprobantes.";

        /// <summary>Mensaje CertificateExpiresIn.</summary>
        public const string CertificateExpiresIn = "El certificado digital de {0} vence en {1} {2}. Renuévalo y súbelo para no interrumpir la emisión de comprobantes.";

        /// <summary>Mensaje SupportHtml.</summary>
        public const string SupportHtml = " ¿Necesitas ayuda? Escríbenos a <a href=\"mailto:{0}\" style=\"color:#0e7490;\">{0}</a>.";

    }

    /// <summary>Mensajes de empresas y comprobantes de pago.</summary>
    public static class CompanyAndVoucher
    {
        /// <summary>Mensaje RequiredLegalName.</summary>
        public const string RequiredLegalName = "Escribe la razón social (como figura en SUNAT).";

        /// <summary>Mensaje RequiredAddress.</summary>
        public const string RequiredAddress = "Escribe la dirección del domicilio fiscal.";

        /// <summary>Mensaje VoucherRejected.</summary>
        public const string VoucherRejected = "El voucher fue rechazado. Para enviar otra evidencia, crea una nueva orden y revisa las condiciones.";

        /// <summary>Mensaje VoucherAlreadyExists.</summary>
        public const string VoucherAlreadyExists = "Esta orden ya tiene un voucher. Consulta su estado.";

    }

    /// <summary>Mensajes de las operaciones HTTP.</summary>
    public static class EndpointOperations
    {
        /// <summary>Reporte de telemetría recibido.</summary>
        public const string TelemetryReceived = "Reporte recibido correctamente.";

        /// <summary>Mensaje PlataformaPanelConsultarEliminacionTarjeta.</summary>
        public const string PlataformaPanelConsultarEliminacionTarjeta = "Consulta de eliminación de tarjeta procesada.";

        /// <summary>Mensaje PlataformaPanelConciliarTarjeta.</summary>
        public const string PlataformaPanelConciliarTarjeta = "Conciliación de tarjeta procesada.";

        /// <summary>Mensaje PlataformaPanelListarTarjetasPendientes.</summary>
        public const string PlataformaPanelListarTarjetasPendientes = "Tarjetas pendientes consultadas correctamente.";

        /// <summary>Mensaje PlataformaPanelConciliar.</summary>
        public const string PlataformaPanelConciliar = "Conciliación administrativa procesada.";

        /// <summary>Mensaje PlataformaPanelCerrarIntento.</summary>
        public const string PlataformaPanelCerrarIntento = "Cierre de intento procesado.";

        /// <summary>Mensaje PlataformaPanelListarIntentosPendientes.</summary>
        public const string PlataformaPanelListarIntentosPendientes = "Intentos pendientes consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelRevisarIncidencia.</summary>
        public const string PlataformaPanelRevisarIncidencia = "Revisión de incidencia procesada.";

        /// <summary>Mensaje PlataformaPanelListarIncidencias.</summary>
        public const string PlataformaPanelListarIncidencias = "Incidencias consultadas correctamente.";

        /// <summary>Mensaje PlataformaPanelObtener.</summary>
        public const string PlataformaPanelObtener = "Indicadores de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarPagosCuenta.</summary>
        public const string PlataformaPanelListarPagosCuenta = "Pagos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarPeriodosCuenta.</summary>
        public const string PlataformaPanelListarPeriodosCuenta = "Períodos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarCuentas.</summary>
        public const string PlataformaPanelListarCuentas = "Cuentas consultadas correctamente.";

        /// <summary>Mensaje ComprobantesCompartidosObtener.</summary>
        public const string ComprobantesCompartidosObtener = "Comprobante compartido consultado correctamente.";

        /// <summary>Mensaje HealthGet.</summary>
        public const string HealthGet = "Estado del servicio consultado correctamente.";


        /// <summary>Mensaje SeguridadListarPermisos.</summary>
        public const string SeguridadListarPermisos = "Permisos consultados correctamente.";

        /// <summary>Mensaje SeguridadListarPerfiles.</summary>
        public const string SeguridadListarPerfiles = "Perfiles consultados correctamente.";

        /// <summary>Mensaje SeguridadCrearPerfil.</summary>
        public const string SeguridadCrearPerfil = "Perfil registrado correctamente.";

        /// <summary>Mensaje SeguridadActualizarPerfil.</summary>
        public const string SeguridadActualizarPerfil = "Perfil actualizado correctamente.";

        /// <summary>Mensaje SeguridadEliminarPerfil.</summary>
        public const string SeguridadEliminarPerfil = "Eliminación del perfil procesada.";

        /// <summary>Mensaje SeguridadListarUsuarios.</summary>
        public const string SeguridadListarUsuarios = "Usuarios consultados correctamente.";

        /// <summary>Mensaje SeguridadAgregarUsuario.</summary>
        public const string SeguridadAgregarUsuario = "Acceso del usuario procesado.";

        /// <summary>Mensaje SeguridadActualizarAcceso.</summary>
        public const string SeguridadActualizarAcceso = "Acceso del usuario actualizado correctamente.";

        /// <summary>Mensaje SeguridadQuitarAcceso.</summary>
        public const string SeguridadQuitarAcceso = "Retiro de acceso del usuario procesado.";

        /// <summary>Mensaje SeguridadRestablecerAcceso.</summary>
        public const string SeguridadRestablecerAcceso = "Solicitud de restablecimiento de acceso procesada.";

        /// <summary>Mensaje SeguridadCuentaEstado.</summary>
        public const string SeguridadCuentaEstado = "Estado de seguridad consultado correctamente.";

        /// <summary>Mensaje SeguridadCuentaIniciarMfa.</summary>
        public const string SeguridadCuentaIniciarMfa = "Configuración de verificación en dos pasos iniciada.";

        /// <summary>Mensaje SeguridadCuentaConfirmarMfa.</summary>
        public const string SeguridadCuentaConfirmarMfa = "Verificación en dos pasos activada correctamente.";

        /// <summary>Mensaje SeguridadCuentaRegenerarCodigos.</summary>
        public const string SeguridadCuentaRegenerarCodigos = "Códigos de recuperación generados correctamente.";

        /// <summary>Mensaje SeguridadCuentaDesactivarMfa.</summary>
        public const string SeguridadCuentaDesactivarMfa = "Desactivación de verificación en dos pasos procesada.";

        /// <summary>Mensaje SeguridadCuentaEnviarCodigoTelefono.</summary>
        public const string SeguridadCuentaEnviarCodigoTelefono = "Solicitud de código al teléfono procesada.";

        /// <summary>Mensaje SeguridadCuentaVerificarTelefono.</summary>
        public const string SeguridadCuentaVerificarTelefono = "Verificación del teléfono procesada.";

        /// <summary>Mensaje SeguridadCuentaActividad.</summary>
        public const string SeguridadCuentaActividad = "Actividad de seguridad consultada correctamente.";

        /// <summary>Mensaje SeguridadCuentaReautenticar.</summary>
        public const string SeguridadCuentaReautenticar = "Identidad verificada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoRegistrar.</summary>
        public const string SolicitudesPlanPersonalizadoRegistrar = "Solicitud de plan personalizado registrada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoRetirar.</summary>
        public const string SolicitudesPlanPersonalizadoRetirar = "Retiro de solicitud procesado.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoObtenerPropuesta.</summary>
        public const string SolicitudesPlanPersonalizadoObtenerPropuesta = "Propuesta personalizada consultada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoHistorial.</summary>
        public const string SolicitudesPlanPersonalizadoHistorial = "Historial de propuestas consultado correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCotizarInmediata.</summary>
        public const string SolicitudesPlanPersonalizadoCotizarInmediata = "Cotización personalizada consultada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoAceptar.</summary>
        public const string SolicitudesPlanPersonalizadoAceptar = "Aceptación de propuesta procesada.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrden.</summary>
        public const string SolicitudesPlanPersonalizadoCrearOrden = "Orden de propuesta creada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrdenInmediata.</summary>
        public const string SolicitudesPlanPersonalizadoCrearOrdenInmediata = "Orden personalizada creada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoAplicarGratuita.</summary>
        public const string SolicitudesPlanPersonalizadoAplicarGratuita = "Aplicación de propuesta procesada.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoListar.</summary>
        public const string SolicitudesPlanPersonalizadoListar = "Solicitudes de planes personalizados consultadas correctamente.";

        /// <summary>Mensaje SuscripcionConsultarMediosPago.</summary>
        public const string SuscripcionConsultarMediosPago = "Medios de pago consultados correctamente.";

        /// <summary>Mensaje SuscripcionConsultarTransferencia.</summary>
        public const string SuscripcionConsultarTransferencia = "Datos de transferencia consultados correctamente.";

        /// <summary>Mensaje SuscripcionListarPlanes.</summary>
        public const string SuscripcionListarPlanes = "Planes de suscripción consultados correctamente.";

        /// <summary>Mensaje SuscripcionObtener.</summary>
        public const string SuscripcionObtener = "Suscripción consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizar.</summary>
        public const string SuscripcionCotizar = "Cotización consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizarCupon.</summary>
        public const string SuscripcionCotizarCupon = "Cotización del cupón consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizarCambio.</summary>
        public const string SuscripcionCotizarCambio = "Cotización del cambio de plan consultada correctamente.";

        /// <summary>Mensaje SuscripcionCrearOrden.</summary>
        public const string SuscripcionCrearOrden = "Orden de contratación creada correctamente.";

        /// <summary>Mensaje SuscripcionCrearOrdenConCupon.</summary>
        public const string SuscripcionCrearOrdenConCupon = "Orden con cupón creada correctamente.";

        /// <summary>Mensaje SuscripcionAplicarCuponSinCobro.</summary>
        public const string SuscripcionAplicarCuponSinCobro = "Aplicación del cupón procesada.";

        /// <summary>Mensaje SuscripcionLiberarCupon.</summary>
        public const string SuscripcionLiberarCupon = "Liberación del cupón procesada.";

        /// <summary>Mensaje SuscripcionCrearOrdenCambio.</summary>
        public const string SuscripcionCrearOrdenCambio = "Orden de cambio de plan creada correctamente.";

        /// <summary>Mensaje SuscripcionAceptarOrdenCambio.</summary>
        public const string SuscripcionAceptarOrdenCambio = "Aceptación de orden procesada.";

        /// <summary>Mensaje SuscripcionAplicarCambioSinCobro.</summary>
        public const string SuscripcionAplicarCambioSinCobro = "Cambio de plan procesado.";

        /// <summary>Mensaje SuscripcionListarOrdenes.</summary>
        public const string SuscripcionListarOrdenes = "Órdenes de contratación consultadas correctamente.";

        /// <summary>Mensaje SuscripcionPrepararCheckout.</summary>
        public const string SuscripcionPrepararCheckout = "Proceso de pago preparado correctamente.";

        /// <summary>Mensaje SuscripcionObtenerCheckout.</summary>
        public const string SuscripcionObtenerCheckout = "Proceso de pago consultado correctamente.";

        /// <summary>Mensaje SuscripcionVerificarPago.</summary>
        public const string SuscripcionVerificarPago = "Verificación de pago procesada.";

        /// <summary>Mensaje SuscripcionConciliarPago.</summary>
        public const string SuscripcionConciliarPago = "Conciliación de pago procesada.";

        /// <summary>Mensaje SuscripcionCrearCargo.</summary>
        public const string SuscripcionCrearCargo = "Solicitud de cargo procesada.";

        /// <summary>Mensaje SuscripcionPrepararSesionIzipay.</summary>
        public const string SuscripcionPrepararSesionIzipay = "Sesión de pago preparada correctamente.";

        /// <summary>Mensaje SuscripcionConsultarIzipay.</summary>
        public const string SuscripcionConsultarIzipay = "Estado de la sesión de pago consultado correctamente.";

        /// <summary>Mensaje SuscripcionContinuarCargo.</summary>
        public const string SuscripcionContinuarCargo = "Continuación del cargo procesada.";

        /// <summary>Mensaje SuscripcionConsultarCargo.</summary>
        public const string SuscripcionConsultarCargo = "Estado del cargo consultado correctamente.";

        /// <summary>Mensaje SuscripcionRegistrarVoucher.</summary>
        public const string SuscripcionRegistrarVoucher = "Voucher de transferencia registrado correctamente.";

        /// <summary>Mensaje SuscripcionObtenerVoucher.</summary>
        public const string SuscripcionObtenerVoucher = "Voucher de transferencia consultado correctamente.";

        /// <summary>Mensaje TarjetasPagoCondiciones.</summary>
        public const string TarjetasPagoCondiciones = "Condiciones de tarjetas consultadas correctamente.";

        /// <summary>Mensaje TarjetasPagoListar.</summary>
        public const string TarjetasPagoListar = "Tarjetas de pago consultadas correctamente.";

        /// <summary>Mensaje TarjetasPagoRegistrar.</summary>
        public const string TarjetasPagoRegistrar = "Registro de tarjeta procesado.";

        /// <summary>Mensaje TarjetasPagoAceptacion.</summary>
        public const string TarjetasPagoAceptacion = "Aceptación de condiciones consultada correctamente.";

        /// <summary>Mensaje TarjetasPagoDeshabilitar.</summary>
        public const string TarjetasPagoDeshabilitar = "Deshabilitación de tarjeta procesada.";

        /// <summary>Mensaje TarjetasPagoEliminarEnProveedor.</summary>
        public const string TarjetasPagoEliminarEnProveedor = "Solicitud de eliminación de tarjeta procesada.";


        /// <summary>Mensaje ApiKeysListar.</summary>
        public const string ApiKeysListar = "Claves de API consultadas correctamente.";

        /// <summary>Mensaje ApiKeysCrear.</summary>
        public const string ApiKeysCrear = "Clave de API creada correctamente.";

        /// <summary>Mensaje ApiKeysRevocar.</summary>
        public const string ApiKeysRevocar = "Revocación de clave de API procesada.";

        /// <summary>Mensaje AuditoriaEmpresaListar.</summary>
        public const string AuditoriaEmpresaListar = "Actividad de la empresa consultada correctamente.";

        /// <summary>Mensaje CatalogoProductosBuscarProductos.</summary>
        public const string CatalogoProductosBuscarProductos = "Productos SUNAT consultados correctamente.";

        /// <summary>Mensaje CatalogoProductosValidarProducto.</summary>
        public const string CatalogoProductosValidarProducto = "Consulta del producto SUNAT completada.";

        /// <summary>Mensaje CatalogosObtener.</summary>
        public const string CatalogosObtener = "Catálogo consultado correctamente.";

        /// <summary>Mensaje CatalogoUbigeosBuscarUbigeos.</summary>
        public const string CatalogoUbigeosBuscarUbigeos = "Ubigeos consultados correctamente.";

        /// <summary>Mensaje CredencialesEmpresaObtener.</summary>
        public const string CredencialesEmpresaObtener = "Configuración de credenciales consultada correctamente.";

        /// <summary>Mensaje CredencialesEmpresaGuardar.</summary>
        public const string CredencialesEmpresaGuardar = "Credenciales de la empresa actualizadas correctamente.";

        /// <summary>Mensaje LotesListar.</summary>
        public const string LotesListar = "Lotes consultados correctamente.";

        /// <summary>Mensaje LotesObtener.</summary>
        public const string LotesObtener = "Lote consultado correctamente.";

        /// <summary>Mensaje MiPerfilObtener.</summary>
        public const string MiPerfilObtener = "Perfil consultado correctamente.";

        /// <summary>Mensaje MiPerfilActualizar.</summary>
        public const string MiPerfilActualizar = "Perfil actualizado correctamente.";

        /// <summary>Mensaje PanelObtenerEmpresa.</summary>
        public const string PanelObtenerEmpresa = "Indicadores de la empresa consultados correctamente.";

        /// <summary>Mensaje PanelObtenerMultiempresa.</summary>
        public const string PanelObtenerMultiempresa = "Indicadores multiempresa consultados correctamente.";

        /// <summary>Mensaje PanelObtenerVentas.</summary>
        public const string PanelObtenerVentas = "Reporte de ventas consultado correctamente.";

        /// <summary>Mensaje PlataformaAccesoListar.</summary>
        public const string PlataformaAccesoListar = "Accesos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaAuditoriaAuditoria.</summary>
        public const string PlataformaAuditoriaAuditoria = "Auditoría de plataforma consultada correctamente.";

        /// <summary>Mensaje PlataformaAuditoriaEventosTecnicos.</summary>
        public const string PlataformaAuditoriaEventosTecnicos = "Eventos técnicos consultados correctamente.";

        /// <summary>Mensaje PlataformaCuponesListar.</summary>
        public const string PlataformaCuponesListar = "Cupones consultados correctamente.";

        /// <summary>Mensaje PlataformaCuponesCrear.</summary>
        public const string PlataformaCuponesCrear = "Cupón registrado correctamente.";

        /// <summary>Mensaje PlataformaCuponesDesactivar.</summary>
        public const string PlataformaCuponesDesactivar = "Desactivación del cupón procesada.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaListar.</summary>
        public const string PlataformaDestinosTransferenciaListar = "Destinos de transferencia consultados correctamente.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaCrear.</summary>
        public const string PlataformaDestinosTransferenciaCrear = "Destino de transferencia registrado correctamente.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaDesactivar.</summary>
        public const string PlataformaDestinosTransferenciaDesactivar = "Desactivación del destino de transferencia procesada.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasListar.</summary>
        public const string PlataformaEntidadesFinancierasListar = "Entidades financieras consultadas correctamente.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasCrear.</summary>
        public const string PlataformaEntidadesFinancierasCrear = "Entidad financiera registrada correctamente.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasActualizar.</summary>
        public const string PlataformaEntidadesFinancierasActualizar = "Entidad financiera actualizada correctamente.";

        /// <summary>Mensaje PlataformaPermisosListar.</summary>
        public const string PlataformaPermisosListar = "Permisos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaPermisosCambiar.</summary>
        public const string PlataformaPermisosCambiar = "Permisos de plataforma actualizados correctamente.";

        /// <summary>Mensaje PlataformaPlanesListar.</summary>
        public const string PlataformaPlanesListar = "Planes comerciales consultados correctamente.";

        /// <summary>Mensaje PlataformaPlanesActualizar.</summary>
        public const string PlataformaPlanesActualizar = "Plan comercial actualizado correctamente.";

        /// <summary>Mensaje PlataformaPlanesActualizarBeneficios.</summary>
        public const string PlataformaPlanesActualizarBeneficios = "Beneficios del plan actualizados correctamente.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoCerrar.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoCerrar = "Cierre de solicitud procesado.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoProponer.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoProponer = "Propuesta personalizada registrada correctamente.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoListar.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoListar = "Solicitudes personalizadas consultadas correctamente.";

        /// <summary>Mensaje PlataformaVouchersListar.</summary>
        public const string PlataformaVouchersListar = "Vouchers pendientes consultados correctamente.";

        /// <summary>Mensaje PlataformaVouchersListarResueltos.</summary>
        public const string PlataformaVouchersListarResueltos = "Vouchers resueltos consultados correctamente.";

        /// <summary>Mensaje PlataformaVouchersResolver.</summary>
        public const string PlataformaVouchersResolver = "Revisión del voucher procesada.";

        /// <summary>Mensaje RenovacionAutorizacionCondiciones.</summary>
        public const string RenovacionAutorizacionCondiciones = "Condiciones de renovación consultadas correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionProyectar.</summary>
        public const string RenovacionAutorizacionProyectar = "Proyección de renovación consultada correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionObtener.</summary>
        public const string RenovacionAutorizacionObtener = "Autorización de renovación consultada correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionAutorizar.</summary>
        public const string RenovacionAutorizacionAutorizar = "Autorización de renovación procesada.";

        /// <summary>Mensaje RenovacionAutorizacionRevocar.</summary>
        public const string RenovacionAutorizacionRevocar = "Revocación de renovación procesada.";

    }

    /// <summary>Mensajes de DomainFragments.</summary>
    public static class DomainFragments
    {
        /// <summary>Mensaje ReceiptSeries.</summary>
        public const string ReceiptSeries = "la de una boleta empieza con B y tiene 4 caracteres (por ejemplo B001)";

        /// <summary>Mensaje NoteSeries.</summary>
        public const string NoteSeries = "la de una nota empieza con F o B y tiene 4 caracteres (por ejemplo F001)";

        /// <summary>Mensaje InvoiceSeries.</summary>
        public const string InvoiceSeries = "la de una factura empieza con F y tiene 4 caracteres (por ejemplo F001)";

    }

    /// <summary>Mensajes de DomainFailures.</summary>
    public static class DomainFailures
    {
        /// <summary>Mensaje InvalidPromotion.</summary>
        public const string InvalidPromotion = "La promoción o el período no son válidos.";

        /// <summary>Mensaje AmountOutOfRange.</summary>
        public const string AmountOutOfRange = "El importe debe estar entre 0 y 999 999 999 999.99.";

    }

    /// <summary>Fragmentos compartidos de validación y respuestas técnicas.</summary>
    public static class ValidationFragments
    {
        /// <summary>Fragmento YourNames.</summary>
        public const string YourNames = "tus nombres";

        /// <summary>Fragmento YourPossessive.</summary>
        public const string YourPossessive = "tu";

        /// <summary>Fragmento TheirPossessive.</summary>
        public const string TheirPossessive = "su";


        /// <summary>Plantilla PaternalSurname.</summary>
        public const string PaternalSurname = "{0} apellido paterno";

        /// <summary>Plantilla MaternalSurname.</summary>
        public const string MaternalSurname = "{0} apellido materno";


        /// <summary>Fragmento TaxRate.</summary>
        public const string TaxRate = "La tasa del IGV";

        /// <summary>Fragmento GlobalDiscount.</summary>
        public const string GlobalDiscount = "El descuento global";

        /// <summary>Fragmento ItemDiscount.</summary>
        public const string ItemDiscount = "Ítem {0}: el descuento";

        /// <summary>Fragmento Recipient.</summary>
        public const string Recipient = "del destinatario";

        /// <summary>Fragmento Supplier.</summary>
        public const string Supplier = "del proveedor";

        /// <summary>Fragmento Buyer.</summary>
        public const string Buyer = "del comprador";

        /// <summary>Fragmento Sender.</summary>
        public const string Sender = "del remitente";

        /// <summary>Fragmento FreightPayer.</summary>
        public const string FreightPayer = "de quien paga el flete";

        /// <summary>Fragmento Departure.</summary>
        public const string Departure = "de partida";

        /// <summary>Fragmento Arrival.</summary>
        public const string Arrival = "de llegada";

        /// <summary>Fragmento TaxedOperations.</summary>
        public const string TaxedOperations = "operaciones gravadas";

        /// <summary>Fragmento ExemptOperations.</summary>
        public const string ExemptOperations = "operaciones exoneradas";

        /// <summary>Fragmento UnaffectedOperations.</summary>
        public const string UnaffectedOperations = "operaciones inafectas";

        /// <summary>Fragmento FreeOperations.</summary>
        public const string FreeOperations = "operaciones gratuitas";

        /// <summary>Fragmento ExportOperations.</summary>
        public const string ExportOperations = "operaciones de exportación";

        /// <summary>Fragmento Total.</summary>
        public const string Total = "total";

        /// <summary>Fragmento Igv.</summary>
        public const string Igv = "IGV";

        /// <summary>Fragmento Icbper.</summary>
        public const string Icbper = "ICBPER";

        /// <summary>Fragmento ThreeDsRequired.</summary>
        public const string ThreeDsRequired = "El proveedor requiere autenticación 3DS.";

    }

    /// <summary>Descripciones técnicas sin datos sensibles.</summary>
    public static class ProtectedDescriptions
    {
        /// <summary>Descripción ThreeDsData.</summary>
        public const string ThreeDsData = "Autenticación 3DS [protegida]";

        /// <summary>Descripción TokenizedRequest.</summary>
        public const string TokenizedRequest = "Solicitud de cargo tokenizado [protegida]";

        /// <summary>Descripción AuthenticationRequest.</summary>
        public const string AuthenticationRequest = "Solicitud de autenticación de cargo [protegida]";

        /// <summary>Descripción PaymentRequest.</summary>
        public const string PaymentRequest = "Orden={0}, Importe={1}, Token=[protegido]";

    }
}