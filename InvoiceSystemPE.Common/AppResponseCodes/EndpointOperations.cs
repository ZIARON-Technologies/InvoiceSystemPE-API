namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Mensajes de las operaciones HTTP.</summary>
        public static class EndpointOperations
        {
            /// <summary>Identificador del reporte de telemetría recibido.</summary>
            public const string TelemetryReceived = "EndpointOperations.TelemetryReceived";

            /// <summary>Mensaje PlatformPanelQueryDeletionCard.</summary>
            public const string PlatformPanelQueryDeletionCard = "EndpointOperations.PlatformPanelQueryDeletionCard";

            /// <summary>Mensaje PlatformPanelReconcileCard.</summary>
            public const string PlatformPanelReconcileCard = "EndpointOperations.PlatformPanelReconcileCard";

            /// <summary>Mensaje PlatformPanelListCardsPending.</summary>
            public const string PlatformPanelListCardsPending = "EndpointOperations.PlatformPanelListCardsPending";

            /// <summary>Mensaje PlatformPanelReconcile.</summary>
            public const string PlatformPanelReconcile = "EndpointOperations.PlatformPanelReconcile";

            /// <summary>Mensaje PlatformPanelCloseAttempt.</summary>
            public const string PlatformPanelCloseAttempt = "EndpointOperations.PlatformPanelCloseAttempt";

            /// <summary>Mensaje PlatformPanelListAttemptsPending.</summary>
            public const string PlatformPanelListAttemptsPending = "EndpointOperations.PlatformPanelListAttemptsPending";

            /// <summary>Mensaje PlatformPanelReviewIncident.</summary>
            public const string PlatformPanelReviewIncident = "EndpointOperations.PlatformPanelReviewIncident";

            /// <summary>Mensaje PlatformPanelListIncidents.</summary>
            public const string PlatformPanelListIncidents = "EndpointOperations.PlatformPanelListIncidents";

            /// <summary>Mensaje PlatformPanelGet.</summary>
            public const string PlatformPanelGet = "EndpointOperations.PlatformPanelGet";

            /// <summary>Mensaje PlatformPanelListPaymentsAccount.</summary>
            public const string PlatformPanelListPaymentsAccount = "EndpointOperations.PlatformPanelListPaymentsAccount";

            /// <summary>Mensaje PlatformPanelListPeriodsAccount.</summary>
            public const string PlatformPanelListPeriodsAccount = "EndpointOperations.PlatformPanelListPeriodsAccount";

            /// <summary>Mensaje PlatformPanelListAccounts.</summary>
            public const string PlatformPanelListAccounts = "EndpointOperations.PlatformPanelListAccounts";

            /// <summary>Mensaje DocumentsSharedGet.</summary>
            public const string DocumentsSharedGet = "EndpointOperations.DocumentsSharedGet";

            /// <summary>Mensaje HealthGet.</summary>
            public const string HealthGet = "EndpointOperations.HealthGet";

            /// <summary>Mensaje HealthReadyGet.</summary>
            public const string HealthReadyGet = "EndpointOperations.HealthReadyGet";

            /// <summary>Mensaje HealthExternalGet.</summary>
            public const string HealthExternalGet = "EndpointOperations.HealthExternalGet";


            /// <summary>Mensaje SecurityListPermissions.</summary>
            public const string SecurityListPermissions = "EndpointOperations.SecurityListPermissions";

            /// <summary>Mensaje SecurityListRoles.</summary>
            public const string SecurityListRoles = "EndpointOperations.SecurityListRoles";

            /// <summary>Mensaje SecurityCreateRole.</summary>
            public const string SecurityCreateRole = "EndpointOperations.SecurityCreateRole";

            /// <summary>Mensaje SecurityUpdateRole.</summary>
            public const string SecurityUpdateRole = "EndpointOperations.SecurityUpdateRole";

            /// <summary>Mensaje SecurityDeleteRole.</summary>
            public const string SecurityDeleteRole = "EndpointOperations.SecurityDeleteRole";

            /// <summary>Mensaje SecurityListUsers.</summary>
            public const string SecurityListUsers = "EndpointOperations.SecurityListUsers";

            /// <summary>Mensaje SecurityAddUser.</summary>
            public const string SecurityAddUser = "EndpointOperations.SecurityAddUser";

            /// <summary>Mensaje SecurityUpdateAccess.</summary>
            public const string SecurityUpdateAccess = "EndpointOperations.SecurityUpdateAccess";

            /// <summary>Mensaje SecurityRemoveAccess.</summary>
            public const string SecurityRemoveAccess = "EndpointOperations.SecurityRemoveAccess";

            /// <summary>Mensaje SecurityResetAccess.</summary>
            public const string SecurityResetAccess = "EndpointOperations.SecurityResetAccess";

            /// <summary>Mensaje SecurityAccountStatus.</summary>
            public const string SecurityAccountStatus = "EndpointOperations.SecurityAccountStatus";

            /// <summary>Mensaje SecurityAccountStartMfa.</summary>
            public const string SecurityAccountStartMfa = "EndpointOperations.SecurityAccountStartMfa";

            /// <summary>Mensaje SecurityAccountConfirmMfa.</summary>
            public const string SecurityAccountConfirmMfa = "EndpointOperations.SecurityAccountConfirmMfa";

            /// <summary>Mensaje SecurityAccountRegenerateCodes.</summary>
            public const string SecurityAccountRegenerateCodes = "EndpointOperations.SecurityAccountRegenerateCodes";

            /// <summary>Mensaje SecurityAccountDeactivateMfa.</summary>
            public const string SecurityAccountDeactivateMfa = "EndpointOperations.SecurityAccountDeactivateMfa";

            /// <summary>Mensaje SecurityAccountSendCodePhone.</summary>
            public const string SecurityAccountSendCodePhone = "EndpointOperations.SecurityAccountSendCodePhone";

            /// <summary>Mensaje SecurityAccountVerifyPhone.</summary>
            public const string SecurityAccountVerifyPhone = "EndpointOperations.SecurityAccountVerifyPhone";

            /// <summary>Mensaje SecurityAccountActivity.</summary>
            public const string SecurityAccountActivity = "EndpointOperations.SecurityAccountActivity";

            /// <summary>Mensaje SecurityAccountReauthenticate.</summary>
            public const string SecurityAccountReauthenticate = "EndpointOperations.SecurityAccountReauthenticate";

            /// <summary>Mensaje RequestsCustomPlanRegister.</summary>
            public const string RequestsCustomPlanRegister = "EndpointOperations.RequestsCustomPlanRegister";

            /// <summary>Mensaje RequestsCustomPlanWithdraw.</summary>
            public const string RequestsCustomPlanWithdraw = "EndpointOperations.RequestsCustomPlanWithdraw";

            /// <summary>Mensaje RequestsCustomPlanGetProposal.</summary>
            public const string RequestsCustomPlanGetProposal = "EndpointOperations.RequestsCustomPlanGetProposal";

            /// <summary>Mensaje RequestsCustomPlanHistory.</summary>
            public const string RequestsCustomPlanHistory = "EndpointOperations.RequestsCustomPlanHistory";

            /// <summary>Mensaje RequestsCustomPlanQuoteImmediate.</summary>
            public const string RequestsCustomPlanQuoteImmediate = "EndpointOperations.RequestsCustomPlanQuoteImmediate";

            /// <summary>Mensaje RequestsCustomPlanAccept.</summary>
            public const string RequestsCustomPlanAccept = "EndpointOperations.RequestsCustomPlanAccept";

            /// <summary>Mensaje RequestsCustomPlanCreateOrder.</summary>
            public const string RequestsCustomPlanCreateOrder = "EndpointOperations.RequestsCustomPlanCreateOrder";

            /// <summary>Mensaje RequestsCustomPlanCreateOrderImmediate.</summary>
            public const string RequestsCustomPlanCreateOrderImmediate = "EndpointOperations.RequestsCustomPlanCreateOrderImmediate";

            /// <summary>Mensaje RequestsCustomPlanApplyFree.</summary>
            public const string RequestsCustomPlanApplyFree = "EndpointOperations.RequestsCustomPlanApplyFree";

            /// <summary>Mensaje RequestsCustomPlanList.</summary>
            public const string RequestsCustomPlanList = "EndpointOperations.RequestsCustomPlanList";

            /// <summary>Mensaje SubscriptionQueryMethodsPayment.</summary>
            public const string SubscriptionQueryMethodsPayment = "EndpointOperations.SubscriptionQueryMethodsPayment";

            /// <summary>Mensaje SubscriptionQueryTransfer.</summary>
            public const string SubscriptionQueryTransfer = "EndpointOperations.SubscriptionQueryTransfer";

            /// <summary>Mensaje SubscriptionListPlans.</summary>
            public const string SubscriptionListPlans = "EndpointOperations.SubscriptionListPlans";

            /// <summary>Mensaje SubscriptionGet.</summary>
            public const string SubscriptionGet = "EndpointOperations.SubscriptionGet";

            /// <summary>Mensaje SubscriptionQuote.</summary>
            public const string SubscriptionQuote = "EndpointOperations.SubscriptionQuote";

            /// <summary>Mensaje SubscriptionQuoteCoupon.</summary>
            public const string SubscriptionQuoteCoupon = "EndpointOperations.SubscriptionQuoteCoupon";

            /// <summary>Mensaje SubscriptionQuoteChange.</summary>
            public const string SubscriptionQuoteChange = "EndpointOperations.SubscriptionQuoteChange";

            /// <summary>Mensaje SubscriptionCreateOrder.</summary>
            public const string SubscriptionCreateOrder = "EndpointOperations.SubscriptionCreateOrder";

            /// <summary>Mensaje SubscriptionCreateOrderWithCoupon.</summary>
            public const string SubscriptionCreateOrderWithCoupon = "EndpointOperations.SubscriptionCreateOrderWithCoupon";

            /// <summary>Mensaje SubscriptionApplyCouponWithoutCharge.</summary>
            public const string SubscriptionApplyCouponWithoutCharge = "EndpointOperations.SubscriptionApplyCouponWithoutCharge";

            /// <summary>Mensaje SubscriptionReleaseCoupon.</summary>
            public const string SubscriptionReleaseCoupon = "EndpointOperations.SubscriptionReleaseCoupon";

            /// <summary>Mensaje SubscriptionCreateOrderChange.</summary>
            public const string SubscriptionCreateOrderChange = "EndpointOperations.SubscriptionCreateOrderChange";

            /// <summary>Mensaje SubscriptionAcceptOrderChange.</summary>
            public const string SubscriptionAcceptOrderChange = "EndpointOperations.SubscriptionAcceptOrderChange";

            /// <summary>Mensaje SubscriptionApplyChangeWithoutCharge.</summary>
            public const string SubscriptionApplyChangeWithoutCharge = "EndpointOperations.SubscriptionApplyChangeWithoutCharge";

            /// <summary>Mensaje SubscriptionListOrders.</summary>
            public const string SubscriptionListOrders = "EndpointOperations.SubscriptionListOrders";

            /// <summary>Mensaje SubscriptionPrepareCheckout.</summary>
            public const string SubscriptionPrepareCheckout = "EndpointOperations.SubscriptionPrepareCheckout";

            /// <summary>Mensaje SubscriptionGetCheckout.</summary>
            public const string SubscriptionGetCheckout = "EndpointOperations.SubscriptionGetCheckout";

            /// <summary>Mensaje SubscriptionVerifyPayment.</summary>
            public const string SubscriptionVerifyPayment = "EndpointOperations.SubscriptionVerifyPayment";

            /// <summary>Mensaje SubscriptionReconcilePayment.</summary>
            public const string SubscriptionReconcilePayment = "EndpointOperations.SubscriptionReconcilePayment";

            /// <summary>Mensaje SubscriptionCreateCharge.</summary>
            public const string SubscriptionCreateCharge = "EndpointOperations.SubscriptionCreateCharge";

            /// <summary>Mensaje SubscriptionPrepareSessionIzipay.</summary>
            public const string SubscriptionPrepareSessionIzipay = "EndpointOperations.SubscriptionPrepareSessionIzipay";

            /// <summary>Mensaje SubscriptionQueryIzipay.</summary>
            public const string SubscriptionQueryIzipay = "EndpointOperations.SubscriptionQueryIzipay";

            /// <summary>Mensaje SubscriptionContinueCharge.</summary>
            public const string SubscriptionContinueCharge = "EndpointOperations.SubscriptionContinueCharge";

            /// <summary>Mensaje SubscriptionQueryCharge.</summary>
            public const string SubscriptionQueryCharge = "EndpointOperations.SubscriptionQueryCharge";

            /// <summary>Mensaje SubscriptionRegisterVoucher.</summary>
            public const string SubscriptionRegisterVoucher = "EndpointOperations.SubscriptionRegisterVoucher";

            /// <summary>Mensaje SubscriptionGetVoucher.</summary>
            public const string SubscriptionGetVoucher = "EndpointOperations.SubscriptionGetVoucher";

            /// <summary>Mensaje PaymentCardsTerms.</summary>
            public const string PaymentCardsTerms = "EndpointOperations.PaymentCardsTerms";

            /// <summary>Mensaje PaymentCardsList.</summary>
            public const string PaymentCardsList = "EndpointOperations.PaymentCardsList";

            /// <summary>Mensaje PaymentCardsRegister.</summary>
            public const string PaymentCardsRegister = "EndpointOperations.PaymentCardsRegister";

            /// <summary>Mensaje PaymentCardsAcceptance.</summary>
            public const string PaymentCardsAcceptance = "EndpointOperations.PaymentCardsAcceptance";

            /// <summary>Mensaje PaymentCardsDisable.</summary>
            public const string PaymentCardsDisable = "EndpointOperations.PaymentCardsDisable";

            /// <summary>Mensaje PaymentCardsDeleteEnProvider.</summary>
            public const string PaymentCardsDeleteEnProvider = "EndpointOperations.PaymentCardsDeleteEnProvider";


            /// <summary>Mensaje ApiKeysList.</summary>
            public const string ApiKeysList = "EndpointOperations.ApiKeysList";

            /// <summary>Mensaje ApiKeysCreate.</summary>
            public const string ApiKeysCreate = "EndpointOperations.ApiKeysCreate";

            /// <summary>Mensaje ApiKeysRevoke.</summary>
            public const string ApiKeysRevoke = "EndpointOperations.ApiKeysRevoke";

            /// <summary>Mensaje AuditCompanyList.</summary>
            public const string AuditCompanyList = "EndpointOperations.AuditCompanyList";

            /// <summary>Mensaje CatalogProductsSearchProducts.</summary>
            public const string CatalogProductsSearchProducts = "EndpointOperations.CatalogProductsSearchProducts";

            /// <summary>Mensaje CatalogProductsValidateProduct.</summary>
            public const string CatalogProductsValidateProduct = "EndpointOperations.CatalogProductsValidateProduct";

            /// <summary>Mensaje CatalogsGet.</summary>
            public const string CatalogsGet = "EndpointOperations.CatalogsGet";

            /// <summary>Mensaje CatalogUbigeosSearchUbigeos.</summary>
            public const string CatalogUbigeosSearchUbigeos = "EndpointOperations.CatalogUbigeosSearchUbigeos";

            /// <summary>Mensaje CredentialsCompanyGet.</summary>
            public const string CredentialsCompanyGet = "EndpointOperations.CredentialsCompanyGet";

            /// <summary>Mensaje CredentialsCompanySave.</summary>
            public const string CredentialsCompanySave = "EndpointOperations.CredentialsCompanySave";

            /// <summary>Mensaje BatchesList.</summary>
            public const string BatchesList = "EndpointOperations.BatchesList";

            /// <summary>Mensaje BatchesGet.</summary>
            public const string BatchesGet = "EndpointOperations.BatchesGet";

            /// <summary>Mensaje MyProfileGet.</summary>
            public const string MyProfileGet = "EndpointOperations.MyProfileGet";

            /// <summary>Mensaje MyProfileUpdate.</summary>
            public const string MyProfileUpdate = "EndpointOperations.MyProfileUpdate";

            /// <summary>Mensaje PanelGetCompany.</summary>
            public const string PanelGetCompany = "EndpointOperations.PanelGetCompany";

            /// <summary>Mensaje PanelGetMulticompany.</summary>
            public const string PanelGetMulticompany = "EndpointOperations.PanelGetMulticompany";

            /// <summary>Mensaje PanelGetSales.</summary>
            public const string PanelGetSales = "EndpointOperations.PanelGetSales";

            /// <summary>Mensaje PlatformAccessList.</summary>
            public const string PlatformAccessList = "EndpointOperations.PlatformAccessList";

            /// <summary>Mensaje PlatformAuditAudit.</summary>
            public const string PlatformAuditAudit = "EndpointOperations.PlatformAuditAudit";

            /// <summary>Mensaje PlatformAuditTechnicalEvents.</summary>
            public const string PlatformAuditTechnicalEvents = "EndpointOperations.PlatformAuditTechnicalEvents";

            /// <summary>Mensaje PlatformCouponsList.</summary>
            public const string PlatformCouponsList = "EndpointOperations.PlatformCouponsList";

            /// <summary>Mensaje PlatformCouponsCreate.</summary>
            public const string PlatformCouponsCreate = "EndpointOperations.PlatformCouponsCreate";

            /// <summary>Mensaje PlatformCouponsDeactivate.</summary>
            public const string PlatformCouponsDeactivate = "EndpointOperations.PlatformCouponsDeactivate";

            /// <summary>Mensaje PlatformDestinationsTransferList.</summary>
            public const string PlatformDestinationsTransferList = "EndpointOperations.PlatformDestinationsTransferList";

            /// <summary>Mensaje PlatformDestinationsTransferCreate.</summary>
            public const string PlatformDestinationsTransferCreate = "EndpointOperations.PlatformDestinationsTransferCreate";

            /// <summary>Mensaje PlatformDestinationsTransferDeactivate.</summary>
            public const string PlatformDestinationsTransferDeactivate = "EndpointOperations.PlatformDestinationsTransferDeactivate";

            /// <summary>Mensaje PlatformFinancialInstitutionsList.</summary>
            public const string PlatformFinancialInstitutionsList = "EndpointOperations.PlatformFinancialInstitutionsList";

            /// <summary>Mensaje PlatformFinancialInstitutionsCreate.</summary>
            public const string PlatformFinancialInstitutionsCreate = "EndpointOperations.PlatformFinancialInstitutionsCreate";

            /// <summary>Mensaje PlatformFinancialInstitutionsUpdate.</summary>
            public const string PlatformFinancialInstitutionsUpdate = "EndpointOperations.PlatformFinancialInstitutionsUpdate";

            /// <summary>Mensaje PlatformPermissionsList.</summary>
            public const string PlatformPermissionsList = "EndpointOperations.PlatformPermissionsList";

            /// <summary>Mensaje PlatformPermissionsChange.</summary>
            public const string PlatformPermissionsChange = "EndpointOperations.PlatformPermissionsChange";

            /// <summary>Mensaje PlatformPlansList.</summary>
            public const string PlatformPlansList = "EndpointOperations.PlatformPlansList";

            /// <summary>Mensaje PlatformPlansUpdate.</summary>
            public const string PlatformPlansUpdate = "EndpointOperations.PlatformPlansUpdate";

            /// <summary>Mensaje PlatformPlansUpdateBenefits.</summary>
            public const string PlatformPlansUpdateBenefits = "EndpointOperations.PlatformPlansUpdateBenefits";

            /// <summary>Mensaje PlatformPlansUpdateTranslation.</summary>
            public const string PlatformPlansUpdateTranslation = "EndpointOperations.PlatformPlansUpdateTranslation";

            /// <summary>Mensaje PlatformRequestsCustomPlanClose.</summary>
            public const string PlatformRequestsCustomPlanClose = "EndpointOperations.PlatformRequestsCustomPlanClose";

            /// <summary>Mensaje PlatformRequestsCustomPlanPropose.</summary>
            public const string PlatformRequestsCustomPlanPropose = "EndpointOperations.PlatformRequestsCustomPlanPropose";

            /// <summary>Mensaje PlatformRequestsCustomPlanList.</summary>
            public const string PlatformRequestsCustomPlanList = "EndpointOperations.PlatformRequestsCustomPlanList";

            /// <summary>Mensaje PlatformVouchersList.</summary>
            public const string PlatformVouchersList = "EndpointOperations.PlatformVouchersList";

            /// <summary>Mensaje PlatformVouchersListResolved.</summary>
            public const string PlatformVouchersListResolved = "EndpointOperations.PlatformVouchersListResolved";

            /// <summary>Mensaje PlatformVouchersResolve.</summary>
            public const string PlatformVouchersResolve = "EndpointOperations.PlatformVouchersResolve";

            /// <summary>Mensaje RenewalAuthorizationTerms.</summary>
            public const string RenewalAuthorizationTerms = "EndpointOperations.RenewalAuthorizationTerms";

            /// <summary>Mensaje RenewalAuthorizationProject.</summary>
            public const string RenewalAuthorizationProject = "EndpointOperations.RenewalAuthorizationProject";

            /// <summary>Mensaje RenewalAuthorizationGet.</summary>
            public const string RenewalAuthorizationGet = "EndpointOperations.RenewalAuthorizationGet";

            /// <summary>Mensaje RenewalAuthorizationAuthorize.</summary>
            public const string RenewalAuthorizationAuthorize = "EndpointOperations.RenewalAuthorizationAuthorize";

            /// <summary>Mensaje RenewalAuthorizationRevoke.</summary>
            public const string RenewalAuthorizationRevoke = "EndpointOperations.RenewalAuthorizationRevoke";

            /// <summary>Código de PlatformPermissionsSearch.</summary>
            public const string PlatformPermissionsSearch = "EndpointOperations.PlatformPermissionsSearch";

            /// <summary>Código de PlatformPermissionsListAssigned.</summary>
            public const string PlatformPermissionsListAssigned = "EndpointOperations.PlatformPermissionsListAssigned";

            /// <summary>Código de PlatformPanelReinstatePeriods.</summary>
            public const string PlatformPanelReinstatePeriods = "EndpointOperations.PlatformPanelReinstatePeriods";

            /// <summary>Código de PlatformPanelTrends.</summary>
            public const string PlatformPanelTrends = "EndpointOperations.PlatformPanelTrends";
        }
    }
}