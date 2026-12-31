using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Catalogs;
using InvoiceSystemPE.Application.Customers;
using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Application.Integrations;
using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Application.MyProfile;
using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Application.Monitoring;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Application.Products;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Application.Traceability;
using InvoiceSystemPE.Application.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvoiceSystemPE.Application.ServiceCollection;

/// <summary>
/// Registro de los servicios de la capa Application en el contenedor de dependencias.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa Application (casos de uso).
    /// </summary>
    /// <param name="services">Valor de entrada 'services'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new UserSessionOptions());
        services.TryAddSingleton(new TestOptions());
        // Valores por defecto para procesos sin esas secciones (Worker); la API registra después las de su configuración.
        services.TryAddSingleton(new EmailOptions());
        services.TryAddSingleton(new MfaOptions());
        services.TryAddSingleton(new AccountSecurityOptions());
        services.TryAddSingleton(new IssuanceOptions());
        services.TryAddSingleton(new DocumentSharingOptions());
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<ITextService, TextService>();
        services.AddScoped<ICatalogQueryService, CatalogQueryService>();
        services.AddScoped<IPasswordHistoryService, PasswordHistoryService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        services.AddSingleton<IClientErrorService, ClientErrorService>();
        services.AddScoped<IMyProfileService, MyProfileService>();
        services.AddScoped<IAccountSecurityService, AccountSecurityService>();
        services.AddScoped<ISecurityNotifier, SecurityNotifier>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<ILogoCompanyService, LogoCompanyService>();
        services.AddScoped<ICompanyCredentialService, CompanyCredentialService>();
        services.AddScoped<IUserInvitations, UserInvitations>();
        services.AddScoped<ISecurityService, SecurityService>();
        services.AddScoped<IAccountSupportService, AccountSupportService>();
        services.AddScoped<IPlatformPermissionService, PlatformPermissionService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IApiKeyService, ApiKeyService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ICommercialPlanService, CommercialPlanService>();
        services.AddScoped<ICustomPlanRequestService, CustomPlanRequestService>();
        services.AddScoped<ICustomProposalService, CustomProposalService>();
        services.AddScoped<IImmediateProposalQuoteService, ImmediateProposalQuoteService>();
        services.AddScoped<IPlatformCustomPlanRequestService, PlatformCustomPlanRequestService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IPlanQuoteService, PlanQuoteService>();
        services.AddScoped<ICouponQuoteService, CouponQuoteService>();
        services.AddScoped<IChangeQuoteService, ChangeQuoteService>();
        services.AddScoped<IAdministrativeReconciliationService, AdministrativeReconciliationService>();
        services.AddScoped<IPromoRenewalQuoteService, PromoRenewalQuoteService>();
        services.AddScoped<ISubscriptionOrderService, SubscriptionOrderService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IPaymentEventProcessor, PaymentEventProcessor>();
        services.AddScoped<ITokenizedChargesService, TokenizedChargesService>();
        services.AddScoped<IPaymentCardService, PaymentCardService>();
        services.AddScoped<ICardReconciliationService, CardReconciliationService>();
        services.AddScoped<IRenewalAuthorizationService, RenewalAuthorizationService>();
        services.AddScoped<IRenewalProjectionService, RenewalProjectionService>();
        services.AddScoped<IRenewalSubmissionService, RenewalSubmissionService>();
        services.AddScoped<IRenewalProcessorService, RenewalProcessorService>();
        services.AddScoped<ITransferVoucherService, TransferVoucherService>();
        services.AddScoped<ITransferInformationService, TransferInformationService>();
        services.AddScoped<IPaymentAvailabilityService, PaymentAvailabilityService>();
        services.AddScoped<IIzipaySessionService, IzipaySessionService>();
        services.AddScoped<IIzipayNotificationProcessor, IzipayNotificationProcessor>();
        services.AddScoped<ITransferDestinationService, TransferDestinationService>();
        services.AddScoped<IVoucherReviewService, VoucherReviewService>();
        services.AddScoped<IFinancialInstitutionService, FinancialInstitutionService>();
        services.AddScoped<IPlatformPanelService, PlatformPanelService>();
        services.AddScoped<IDocumentSeriesService, DocumentSeriesService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IIssuanceShortcutsService, IssuanceShortcutsService>();
        services.AddScoped<IDespatchAdviceService, DespatchAdviceService>();
        services.AddScoped<IWebhooksService, WebhooksService>();
        services.AddScoped<IWebhookProcessor, WebhookProcessor>();
        services.AddScoped<IWebhookPublisher, WebhookPublisher>();
        services.AddScoped<IBulkDownloadService, BulkDownloadService>();
        services.AddScoped<IDocumentEmailService, DocumentEmailService>();
        services.AddScoped<IDocumentSharingService, DocumentSharingService>();
        services.AddScoped<IPanelService, PanelService>();
        services.AddScoped<IEmailAlertsService, EmailAlertsService>();
        services.AddScoped<IRenewalNoticeService, RenewalNoticeService>();
        services.AddScoped<ICouponReservationService, CouponReservationService>();
        services.AddScoped<IDocumentSubmitter, DocumentSubmitter>();
        services.AddScoped<ISunatBatchService, SunatBatchService>();
        services.AddScoped<ISunatBatchProcessor, SunatBatchProcessor>();

        return services;
    }
}