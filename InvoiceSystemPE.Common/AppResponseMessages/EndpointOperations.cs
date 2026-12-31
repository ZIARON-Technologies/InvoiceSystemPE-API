namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de las operaciones HTTP.</summary>
    public static class EndpointOperations
    {
        /// <summary>Reporte de telemetría recibido.</summary>
        public const string TelemetryReceived = "Reporte recibido correctamente.";

        /// <summary>Mensaje PlatformPanelQueryDeletionCard.</summary>
        public const string PlatformPanelQueryDeletionCard = "Consulta de eliminación de tarjeta procesada.";

        /// <summary>Mensaje PlatformPanelReconcileCard.</summary>
        public const string PlatformPanelReconcileCard = "Conciliación de tarjeta procesada.";

        /// <summary>Mensaje PlatformPanelListCardsPending.</summary>
        public const string PlatformPanelListCardsPending = "Tarjetas pendientes consultadas correctamente.";

        /// <summary>Mensaje PlatformPanelReconcile.</summary>
        public const string PlatformPanelReconcile = "Conciliación administrativa procesada.";

        /// <summary>Mensaje PlatformPanelCloseAttempt.</summary>
        public const string PlatformPanelCloseAttempt = "Cierre de intento procesado.";

        /// <summary>Mensaje PlatformPanelListAttemptsPending.</summary>
        public const string PlatformPanelListAttemptsPending = "Intentos pendientes consultados correctamente.";

        /// <summary>Mensaje PlatformPanelReviewIncident.</summary>
        public const string PlatformPanelReviewIncident = "Revisión de incidencia procesada.";

        /// <summary>Mensaje PlatformPanelListIncidents.</summary>
        public const string PlatformPanelListIncidents = "Incidencias consultadas correctamente.";

        /// <summary>Mensaje PlatformPanelGet.</summary>
        public const string PlatformPanelGet = "Indicadores de plataforma consultados correctamente.";

        /// <summary>Mensaje PlatformPanelListPaymentsAccount.</summary>
        public const string PlatformPanelListPaymentsAccount = "Pagos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlatformPanelListPeriodsAccount.</summary>
        public const string PlatformPanelListPeriodsAccount = "Períodos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlatformPanelListAccounts.</summary>
        public const string PlatformPanelListAccounts = "Cuentas consultadas correctamente.";

        /// <summary>Mensaje DocumentsSharedGet.</summary>
        public const string DocumentsSharedGet = "Comprobante compartido consultado correctamente.";

        /// <summary>Mensaje HealthGet.</summary>
        public const string HealthGet = "Estado del servicio consultado correctamente.";

        /// <summary>Mensaje HealthReadyGet.</summary>
        public const string HealthReadyGet = "El servicio y sus dependencias están listos.";

        /// <summary>Mensaje HealthExternalGet.</summary>
        public const string HealthExternalGet = "Estado de los servicios externos consultado correctamente.";


        /// <summary>Mensaje SecurityListPermissions.</summary>
        public const string SecurityListPermissions = "Permisos consultados correctamente.";

        /// <summary>Mensaje SecurityListRoles.</summary>
        public const string SecurityListRoles = "Perfiles consultados correctamente.";

        /// <summary>Mensaje SecurityCreateRole.</summary>
        public const string SecurityCreateRole = "Perfil registrado correctamente.";

        /// <summary>Mensaje SecurityUpdateRole.</summary>
        public const string SecurityUpdateRole = "Perfil actualizado correctamente.";

        /// <summary>Mensaje SecurityDeleteRole.</summary>
        public const string SecurityDeleteRole = "Eliminación del perfil procesada.";

        /// <summary>Mensaje SecurityListUsers.</summary>
        public const string SecurityListUsers = "Usuarios consultados correctamente.";

        /// <summary>Mensaje SecurityAddUser.</summary>
        public const string SecurityAddUser = "Acceso del usuario procesado.";

        /// <summary>Mensaje SecurityUpdateAccess.</summary>
        public const string SecurityUpdateAccess = "Acceso del usuario actualizado correctamente.";

        /// <summary>Mensaje SecurityRemoveAccess.</summary>
        public const string SecurityRemoveAccess = "Retiro de acceso del usuario procesado.";

        /// <summary>Mensaje SecurityResetAccess.</summary>
        public const string SecurityResetAccess = "Solicitud de restablecimiento de acceso procesada.";

        /// <summary>Mensaje SecurityAccountStatus.</summary>
        public const string SecurityAccountStatus = "Estado de seguridad consultado correctamente.";

        /// <summary>Mensaje SecurityAccountStartMfa.</summary>
        public const string SecurityAccountStartMfa = "Configuración de verificación en dos pasos iniciada.";

        /// <summary>Mensaje SecurityAccountConfirmMfa.</summary>
        public const string SecurityAccountConfirmMfa = "Verificación en dos pasos activada correctamente.";

        /// <summary>Mensaje SecurityAccountRegenerateCodes.</summary>
        public const string SecurityAccountRegenerateCodes = "Códigos de recuperación generados correctamente.";

        /// <summary>Mensaje SecurityAccountDeactivateMfa.</summary>
        public const string SecurityAccountDeactivateMfa = "Desactivación de verificación en dos pasos procesada.";

        /// <summary>Mensaje SecurityAccountSendCodePhone.</summary>
        public const string SecurityAccountSendCodePhone = "Solicitud de código al teléfono procesada.";

        /// <summary>Mensaje SecurityAccountVerifyPhone.</summary>
        public const string SecurityAccountVerifyPhone = "Verificación del teléfono procesada.";

        /// <summary>Mensaje SecurityAccountActivity.</summary>
        public const string SecurityAccountActivity = "Actividad de seguridad consultada correctamente.";

        /// <summary>Mensaje SecurityAccountReauthenticate.</summary>
        public const string SecurityAccountReauthenticate = "Identidad verificada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanRegister.</summary>
        public const string RequestsCustomPlanRegister = "Solicitud de plan personalizado registrada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanWithdraw.</summary>
        public const string RequestsCustomPlanWithdraw = "Retiro de solicitud procesado.";

        /// <summary>Mensaje RequestsCustomPlanGetProposal.</summary>
        public const string RequestsCustomPlanGetProposal = "Propuesta personalizada consultada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanHistory.</summary>
        public const string RequestsCustomPlanHistory = "Historial de propuestas consultado correctamente.";

        /// <summary>Mensaje RequestsCustomPlanQuoteImmediate.</summary>
        public const string RequestsCustomPlanQuoteImmediate = "Cotización personalizada consultada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanAccept.</summary>
        public const string RequestsCustomPlanAccept = "Aceptación de propuesta procesada.";

        /// <summary>Mensaje RequestsCustomPlanCreateOrder.</summary>
        public const string RequestsCustomPlanCreateOrder = "Orden de propuesta creada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanCreateOrderImmediate.</summary>
        public const string RequestsCustomPlanCreateOrderImmediate = "Orden personalizada creada correctamente.";

        /// <summary>Mensaje RequestsCustomPlanApplyFree.</summary>
        public const string RequestsCustomPlanApplyFree = "Aplicación de propuesta procesada.";

        /// <summary>Mensaje RequestsCustomPlanList.</summary>
        public const string RequestsCustomPlanList = "Solicitudes de planes personalizados consultadas correctamente.";

        /// <summary>Mensaje SubscriptionQueryMethodsPayment.</summary>
        public const string SubscriptionQueryMethodsPayment = "Medios de pago consultados correctamente.";

        /// <summary>Mensaje SubscriptionQueryTransfer.</summary>
        public const string SubscriptionQueryTransfer = "Datos de transferencia consultados correctamente.";

        /// <summary>Mensaje SubscriptionListPlans.</summary>
        public const string SubscriptionListPlans = "Planes de suscripción consultados correctamente.";

        /// <summary>Mensaje SubscriptionGet.</summary>
        public const string SubscriptionGet = "Suscripción consultada correctamente.";

        /// <summary>Mensaje SubscriptionQuote.</summary>
        public const string SubscriptionQuote = "Cotización consultada correctamente.";

        /// <summary>Mensaje SubscriptionQuoteCoupon.</summary>
        public const string SubscriptionQuoteCoupon = "Cotización del cupón consultada correctamente.";

        /// <summary>Mensaje SubscriptionQuoteChange.</summary>
        public const string SubscriptionQuoteChange = "Cotización del cambio de plan consultada correctamente.";

        /// <summary>Mensaje SubscriptionCreateOrder.</summary>
        public const string SubscriptionCreateOrder = "Orden de contratación creada correctamente.";

        /// <summary>Mensaje SubscriptionCreateOrderWithCoupon.</summary>
        public const string SubscriptionCreateOrderWithCoupon = "Orden con cupón creada correctamente.";

        /// <summary>Mensaje SubscriptionApplyCouponWithoutCharge.</summary>
        public const string SubscriptionApplyCouponWithoutCharge = "Aplicación del cupón procesada.";

        /// <summary>Mensaje SubscriptionReleaseCoupon.</summary>
        public const string SubscriptionReleaseCoupon = "Liberación del cupón procesada.";

        /// <summary>Mensaje SubscriptionCreateOrderChange.</summary>
        public const string SubscriptionCreateOrderChange = "Orden de cambio de plan creada correctamente.";

        /// <summary>Mensaje SubscriptionAcceptOrderChange.</summary>
        public const string SubscriptionAcceptOrderChange = "Aceptación de orden procesada.";

        /// <summary>Mensaje SubscriptionApplyChangeWithoutCharge.</summary>
        public const string SubscriptionApplyChangeWithoutCharge = "Cambio de plan procesado.";

        /// <summary>Mensaje SubscriptionListOrders.</summary>
        public const string SubscriptionListOrders = "Órdenes de contratación consultadas correctamente.";

        /// <summary>Mensaje SubscriptionPrepareCheckout.</summary>
        public const string SubscriptionPrepareCheckout = "Proceso de pago preparado correctamente.";

        /// <summary>Mensaje SubscriptionGetCheckout.</summary>
        public const string SubscriptionGetCheckout = "Proceso de pago consultado correctamente.";

        /// <summary>Mensaje SubscriptionVerifyPayment.</summary>
        public const string SubscriptionVerifyPayment = "Verificación de pago procesada.";

        /// <summary>Mensaje SubscriptionReconcilePayment.</summary>
        public const string SubscriptionReconcilePayment = "Conciliación de pago procesada.";

        /// <summary>Mensaje SubscriptionCreateCharge.</summary>
        public const string SubscriptionCreateCharge = "Solicitud de cargo procesada.";

        /// <summary>Mensaje SubscriptionPrepareSessionIzipay.</summary>
        public const string SubscriptionPrepareSessionIzipay = "Sesión de pago preparada correctamente.";

        /// <summary>Mensaje SubscriptionQueryIzipay.</summary>
        public const string SubscriptionQueryIzipay = "Estado de la sesión de pago consultado correctamente.";

        /// <summary>Mensaje SubscriptionContinueCharge.</summary>
        public const string SubscriptionContinueCharge = "Continuación del cargo procesada.";

        /// <summary>Mensaje SubscriptionQueryCharge.</summary>
        public const string SubscriptionQueryCharge = "Estado del cargo consultado correctamente.";

        /// <summary>Mensaje SubscriptionRegisterVoucher.</summary>
        public const string SubscriptionRegisterVoucher = "Voucher de transferencia registrado correctamente.";

        /// <summary>Mensaje SubscriptionGetVoucher.</summary>
        public const string SubscriptionGetVoucher = "Voucher de transferencia consultado correctamente.";

        /// <summary>Mensaje PaymentCardsTerms.</summary>
        public const string PaymentCardsTerms = "Condiciones de tarjetas consultadas correctamente.";

        /// <summary>Mensaje PaymentCardsList.</summary>
        public const string PaymentCardsList = "Tarjetas de pago consultadas correctamente.";

        /// <summary>Mensaje PaymentCardsRegister.</summary>
        public const string PaymentCardsRegister = "Registro de tarjeta procesado.";

        /// <summary>Mensaje PaymentCardsAcceptance.</summary>
        public const string PaymentCardsAcceptance = "Aceptación de condiciones consultada correctamente.";

        /// <summary>Mensaje PaymentCardsDisable.</summary>
        public const string PaymentCardsDisable = "Deshabilitación de tarjeta procesada.";

        /// <summary>Mensaje PaymentCardsDeleteEnProvider.</summary>
        public const string PaymentCardsDeleteEnProvider = "Solicitud de eliminación de tarjeta procesada.";


        /// <summary>Mensaje ApiKeysList.</summary>
        public const string ApiKeysList = "Claves de API consultadas correctamente.";

        /// <summary>Mensaje ApiKeysCreate.</summary>
        public const string ApiKeysCreate = "Clave de API creada correctamente.";

        /// <summary>Mensaje ApiKeysRevoke.</summary>
        public const string ApiKeysRevoke = "Revocación de clave de API procesada.";

        /// <summary>Mensaje AuditCompanyList.</summary>
        public const string AuditCompanyList = "Actividad de la empresa consultada correctamente.";

        /// <summary>Mensaje CatalogProductsSearchProducts.</summary>
        public const string CatalogProductsSearchProducts = "Productos SUNAT consultados correctamente.";

        /// <summary>Mensaje CatalogProductsValidateProduct.</summary>
        public const string CatalogProductsValidateProduct = "Consulta del producto SUNAT completada.";

        /// <summary>Mensaje CatalogsGet.</summary>
        public const string CatalogsGet = "Catálogo consultado correctamente.";

        /// <summary>Mensaje CatalogUbigeosSearchUbigeos.</summary>
        public const string CatalogUbigeosSearchUbigeos = "Ubigeos consultados correctamente.";

        /// <summary>Mensaje CredentialsCompanyGet.</summary>
        public const string CredentialsCompanyGet = "Configuración de credenciales consultada correctamente.";

        /// <summary>Mensaje CredentialsCompanySave.</summary>
        public const string CredentialsCompanySave = "Credenciales de la empresa actualizadas correctamente.";

        /// <summary>Mensaje BatchesList.</summary>
        public const string BatchesList = "Lotes consultados correctamente.";

        /// <summary>Mensaje BatchesGet.</summary>
        public const string BatchesGet = "Lote consultado correctamente.";

        /// <summary>Mensaje MyProfileGet.</summary>
        public const string MyProfileGet = "Perfil consultado correctamente.";

        /// <summary>Mensaje MyProfileUpdate.</summary>
        public const string MyProfileUpdate = "Perfil actualizado correctamente.";

        /// <summary>Mensaje PanelGetCompany.</summary>
        public const string PanelGetCompany = "Indicadores de la empresa consultados correctamente.";

        /// <summary>Mensaje PanelGetMulticompany.</summary>
        public const string PanelGetMulticompany = "Indicadores multiempresa consultados correctamente.";

        /// <summary>Mensaje PanelGetSales.</summary>
        public const string PanelGetSales = "Reporte de ventas consultado correctamente.";

        /// <summary>Mensaje PlatformAccessList.</summary>
        public const string PlatformAccessList = "Accesos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlatformAuditAudit.</summary>
        public const string PlatformAuditAudit = "Auditoría de plataforma consultada correctamente.";

        /// <summary>Mensaje PlatformAuditTechnicalEvents.</summary>
        public const string PlatformAuditTechnicalEvents = "Eventos técnicos consultados correctamente.";

        /// <summary>Mensaje PlatformCouponsList.</summary>
        public const string PlatformCouponsList = "Cupones consultados correctamente.";

        /// <summary>Mensaje PlatformCouponsCreate.</summary>
        public const string PlatformCouponsCreate = "Cupón registrado correctamente.";

        /// <summary>Mensaje PlatformCouponsDeactivate.</summary>
        public const string PlatformCouponsDeactivate = "Desactivación del cupón procesada.";

        /// <summary>Mensaje PlatformDestinationsTransferList.</summary>
        public const string PlatformDestinationsTransferList = "Destinos de transferencia consultados correctamente.";

        /// <summary>Mensaje PlatformDestinationsTransferCreate.</summary>
        public const string PlatformDestinationsTransferCreate = "Destino de transferencia registrado correctamente.";

        /// <summary>Mensaje PlatformDestinationsTransferDeactivate.</summary>
        public const string PlatformDestinationsTransferDeactivate = "Desactivación del destino de transferencia procesada.";

        /// <summary>Mensaje PlatformFinancialInstitutionsList.</summary>
        public const string PlatformFinancialInstitutionsList = "Entidades financieras consultadas correctamente.";

        /// <summary>Mensaje PlatformFinancialInstitutionsCreate.</summary>
        public const string PlatformFinancialInstitutionsCreate = "Entidad financiera registrada correctamente.";

        /// <summary>Mensaje PlatformFinancialInstitutionsUpdate.</summary>
        public const string PlatformFinancialInstitutionsUpdate = "Entidad financiera actualizada correctamente.";

        /// <summary>Mensaje PlatformPermissionsList.</summary>
        public const string PlatformPermissionsList = "Permisos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlatformPermissionsChange.</summary>
        public const string PlatformPermissionsChange = "Permisos de plataforma actualizados correctamente.";

        /// <summary>Mensaje PlatformPlansList.</summary>
        public const string PlatformPlansList = "Planes comerciales consultados correctamente.";

        /// <summary>Mensaje PlatformPlansUpdate.</summary>
        public const string PlatformPlansUpdate = "Plan comercial actualizado correctamente.";

        /// <summary>Mensaje PlatformPlansUpdateBenefits.</summary>
        public const string PlatformPlansUpdateBenefits = "Beneficios del plan actualizados correctamente.";

        /// <summary>Mensaje PlatformPlansUpdateTranslation.</summary>
        public const string PlatformPlansUpdateTranslation = "Traducción del plan actualizada correctamente.";

        /// <summary>Mensaje PlatformRequestsCustomPlanClose.</summary>
        public const string PlatformRequestsCustomPlanClose = "Cierre de solicitud procesado.";

        /// <summary>Mensaje PlatformRequestsCustomPlanPropose.</summary>
        public const string PlatformRequestsCustomPlanPropose = "Propuesta personalizada registrada correctamente.";

        /// <summary>Mensaje PlatformRequestsCustomPlanList.</summary>
        public const string PlatformRequestsCustomPlanList = "Solicitudes personalizadas consultadas correctamente.";

        /// <summary>Mensaje PlatformVouchersList.</summary>
        public const string PlatformVouchersList = "Vouchers pendientes consultados correctamente.";

        /// <summary>Mensaje PlatformVouchersListResolved.</summary>
        public const string PlatformVouchersListResolved = "Vouchers resueltos consultados correctamente.";

        /// <summary>Mensaje PlatformVouchersResolve.</summary>
        public const string PlatformVouchersResolve = "Revisión del voucher procesada.";

        /// <summary>Mensaje RenewalAuthorizationTerms.</summary>
        public const string RenewalAuthorizationTerms = "Condiciones de renovación consultadas correctamente.";

        /// <summary>Mensaje RenewalAuthorizationProject.</summary>
        public const string RenewalAuthorizationProject = "Proyección de renovación consultada correctamente.";

        /// <summary>Mensaje RenewalAuthorizationGet.</summary>
        public const string RenewalAuthorizationGet = "Autorización de renovación consultada correctamente.";

        /// <summary>Mensaje RenewalAuthorizationAuthorize.</summary>
        public const string RenewalAuthorizationAuthorize = "Autorización de renovación procesada.";

        /// <summary>Mensaje RenewalAuthorizationRevoke.</summary>
        public const string RenewalAuthorizationRevoke = "Revocación de renovación procesada.";

        /// <summary>Mensaje PlatformPermissionsSearch.</summary>
        public const string PlatformPermissionsSearch = "Usuario encontrado.";

        /// <summary>Mensaje PlatformPermissionsListAssigned.</summary>
        public const string PlatformPermissionsListAssigned = "Asignaciones de plataforma consultadas correctamente.";

        /// <summary>Mensaje PlatformPanelReinstatePeriods.</summary>
        public const string PlatformPanelReinstatePeriods = "Períodos rehabilitados correctamente.";

        /// <summary>Mensaje PlatformPanelTrends.</summary>
        public const string PlatformPanelTrends = "Tendencias de la plataforma consultadas correctamente.";
    }
}