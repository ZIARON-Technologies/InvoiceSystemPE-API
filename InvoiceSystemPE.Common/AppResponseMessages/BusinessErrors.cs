namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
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
        public const string Conflict076 = "El cierre de intentos está deshabilitado hasta definir el plazo de gracia (Payments:Reconciliation:ClosingGraceHours).";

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

        /// <summary>Logo no válido.</summary>
        public const string Validation139 = "El logo debe ser una imagen PNG o JPG de hasta 500 KB.";

        /// <summary>Descuento del ítem no válido.</summary>
        public const string Validation140 = "El descuento debe ser mayor o igual a cero y menor que el importe del ítem; usa el monto o el porcentaje, no ambos.";

        /// <summary>Contraseña ya usada.</summary>
        public const string Validation141 = "Ya usaste esa contraseña. Elige una distinta de la actual y de las últimas 4 que usaste.";

        /// <summary>Usuario de plataforma no encontrado por correo.</summary>
        public const string NotFound041 = "No encontramos un usuario con ese correo.";

        /// <summary>Rehabilitación de períodos no disponible.</summary>
        public const string Conflict178 = "No hay períodos bloqueados para rehabilitar o la cuenta tiene incidencias de pago sin revisar.";

        /// <summary>Anulación ya solicitada y sin respuesta de SUNAT.</summary>
        public const string Conflict179 = "Este comprobante ya tiene una anulación en proceso. Espera la respuesta de SUNAT en Resúmenes y bajas.";

        /// <summary>Venció el plazo de SUNAT para dar de baja el comprobante.</summary>
        public const string Conflict180 = "Ya pasaron los 7 días calendario para dar de baja este comprobante. Para anularlo, emite una nota de crédito por anulación de la operación.";

        /// <summary>El comprobante tiene notas vigentes y no se puede dar de baja.</summary>
        public const string Conflict181 = "Este comprobante tiene notas de crédito o débito vigentes. Da de baja primero esas notas y luego el comprobante.";

        /// <summary>El comprobante ya quedó anulado por una nota de crédito total.</summary>
        public const string Conflict182 = "Este comprobante ya está anulado con una nota de crédito: no admite más notas ni su baja.";

        /// <summary>La nota de crédito no tiene saldo disponible en el comprobante que modifica.</summary>
        public const string Conflict183 = "Las notas de crédito de este comprobante ya suman su total: no queda saldo para otra.";

        /// <summary>El idioma pedido no está disponible.</summary>
        public const string NotFound042 = "Ese idioma no está disponible.";

        /// <summary>El área de textos pedida no existe.</summary>
        public const string Validation142 = "Elige un área de textos válida: api, email o ui.";

        /// <summary>El idioma elegido para el perfil no está disponible.</summary>
        public const string Validation143 = "Elige un idioma disponible.";

        /// <summary>Traducción de plan incompleta o fuera de los límites.</summary>
        public const string Validation144 = "Escribe el nombre (hasta 60 caracteres), la descripción (hasta 180) y un beneficio traducido (hasta 160) por cada beneficio del plan.";
    }
}