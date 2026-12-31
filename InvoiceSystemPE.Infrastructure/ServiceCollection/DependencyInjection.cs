using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DocumentQuery;
using InvoiceSystemPE.Infrastructure.Email;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Interceptors;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Observability;
using InvoiceSystemPE.Infrastructure.Payments;
using InvoiceSystemPE.Infrastructure.Secrets;
using InvoiceSystemPE.Infrastructure.Security;
using InvoiceSystemPE.Infrastructure.Storage;
using InvoiceSystemPE.Infrastructure.Verification;
using InvoiceSystemPE.Infrastructure.Webhooks;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.ServiceCollection;

/// <summary>
/// Registro de los servicios de la capa Infrastructure en el contenedor de dependencias.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa Infrastructure (datos, almacenamiento, secretos y correo).
    /// </summary>
    /// <param name="services">Valor de entrada 'services'.</param>
    /// <param name="configuration">Valor de entrada 'configuration'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // La cadena de conexión viene de user-secrets (local) o de Key Vault / variables de entorno (Azure).
        // Nunca va en appsettings.json si lleva contraseña.
        var text = configuration.GetConnectionString("Default");

        // Una sola instancia por petición: quien fija la empresa (IControlEmpresaActual) y quien la lee (IEmpresaActual).
        services.AddScoped<CurrentCompany>();
        services.AddScoped<ICurrentCompanyControl>(sp => sp.GetRequiredService<CurrentCompany>());
        services.AddScoped<ICurrentCompany>(sp => sp.GetRequiredService<CurrentCompany>());
        // La auditoría nueva se completa con la IP y el seguimiento de la solicitud al guardarse (cualquier repositorio).
        services.AddScoped<CompleteAuditInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options.UseSqlServer(text).AddInterceptors(sp.GetRequiredService<CompleteAuditInterceptor>()));

        // Catálogos SUNAT: tablas maestras (con caché) y su carga inicial.
        services.AddMemoryCache();
        services.AddScoped<ISunatCatalogRepository, SunatCatalogRepository>();
        services.AddScoped<ISunatProductRepository, SunatProductRepository>();

        // Seguridad: usuarios, contraseñas y tokens de sesión.
        // La clave JWT se lee al primer uso: el Worker no la necesita y puede arrancar sin ella.
        services.AddSingleton(sp => JwtOptions.Create(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ISensitiveDataProtector, SensitiveDataProtector>();
        services.AddSingleton<ICardReferenceProtector, CardReferenceProtector>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAccountSecurityRepository, AccountSecurityRepository>();
        services.AddScoped<IAuditLog, AuditLogRepository>();
        services.AddScoped<IDependencyChecker, DependencyChecker>();
        services.AddScoped<IExternalServiceChecker, ExternalServiceChecker>();
        services.AddScoped<IAuditQueryRepository, AuditQueryRepository>();
        // Eventos técnicos (fallos, lentitud, errores del navegador): cola acotada y guardado en lotes en segundo plano.
        var observability = configuration.GetSection(ObservabilityOptions.Section).Get<ObservabilityOptions>() ?? new ObservabilityOptions();
        observability.Validate();
        services.AddSingleton(observability);
        services.AddSingleton<TechnicalEventQueue>();
        services.AddSingleton<ITechnicalEventLog>(sp => sp.GetRequiredService<TechnicalEventQueue>());
        services.AddSingleton<ITechnicalEventReader>(sp => sp.GetRequiredService<TechnicalEventQueue>());
        services.AddHostedService<TechnicalEventRecorder>();
        // Fuera de una solicitud web (Worker, línea de comandos) no hay IP ni navegador; la WebAPI lo reemplaza.
        services.TryAddScoped<ICurrentClient, CustomerWithoutRequest>();
        // Correo: plantillas por operación y medio de envío según Email:Transport (sin proveedor queda deshabilitado).
        services.AddSingleton(sp => EmailSubmissionOptions.Create(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<EmailSubmissionOptions>().Transport switch
        {
            EmailTransport.LocalFolder => ActivatorUtilities.CreateInstance<LocalFolderEmailSender>(sp),
            EmailTransport.Azure => ActivatorUtilities.CreateInstance<AzureEmailSender>(sp, AzureEmailSender.CreateCustomer(sp.GetRequiredService<EmailSubmissionOptions>().Azure)),
            _ => ActivatorUtilities.CreateInstance<DisabledEmailSender>(sp)
        });
        services.AddSingleton<IEmailService, EmailService>();
        // Verificación por teléfono (SMS, llamada, WhatsApp), solo como respaldo: sin proveedor queda deshabilitada.
        services.AddSingleton<IVerificationService, DisabledVerification>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<ISecurityRepository, SecurityRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddScoped<ISubscriptionOrderRepository, SubscriptionOrderRepository>();
        services.AddScoped<IPaymentAttemptRepository, PaymentAttemptRepository>();
        services.AddScoped<IVerifiedPaymentRepository, VerifiedPaymentRepository>();
        services.AddScoped<IPaymentApplicationRepository, PaymentApplicationRepository>();
        services.AddScoped<IPlatformPermissionRepository, PlatformPermissionRepository>();
        services.AddScoped<ITransferVoucherRepository, TransferVoucherRepository>();
        services.AddScoped<IFinancialInstitutionRepository, FinancialInstitutionRepository>();
        services.AddScoped<IPlatformPanelRepository, PlatformPanelRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ICommercialPlanRepository, CommercialPlanRepository>();
        services.AddScoped<ICustomPlanRequestRepository, CustomPlanRequestRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IPaymentCardRepository, PaymentCardRepository>();
        services.AddScoped<IRenewalAuthorizationRepository, RenewalAuthorizationRepository>();
        services.AddScoped<IRenewalReservationRepository, RenewalReservationRepository>();
        services.AddScoped<ICompanyCredentialRepository, CompanyCredentialRepository>();
        services.AddScoped<IUbigeoRepository, UbigeoRepository>();
        services.AddScoped<ISunatResponseCodeRepository, SunatResponseCodeRepository>();
        services.AddScoped<IPermissionCatalogRepository, PermissionCatalogRepository>();
        services.AddScoped<ITextRepository, TextRepository>();

        // Emisión: series, comprobantes, archivos (XML y CDR) y credenciales SUNAT de cada empresa.
        services.AddScoped<IDocumentSeriesRepository, DocumentSeriesRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDespatchAdviceRepository, DespatchAdviceRepository>();
        services.AddScoped<IWebhookRepository, WebhooksRepository>();
        services.AddScoped<IDocumentShareLinkRepository, DocumentShareLinkRepository>();
        services.AddScoped<IPanelRepository, PanelRepository>();
        services.AddScoped<IRenewalNoticeRepository, RenewalNoticeRepository>();
        services.AddScoped<ISunatBatchRepository, SunatBatchRepository>();
        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.Section));
        services.AddSingleton(StorageRegistration.Create);
        services.Configure<FileScanOptions>(configuration.GetSection(FileScanOptions.Section));
        services.AddSingleton<IFileScanner, ClamAvScanner>();
        services.AddScoped<ITransferDestinationRepository, TransferDestinationRepository>();
        services.Configure<BetaCredentialOptions>(configuration.GetSection(BetaCredentialOptions.Section));
        services.Configure<KeyVaultOptions>(configuration.GetSection(KeyVaultOptions.Section));
        // Secretos de las empresas: cifrados en la base (por defecto) o en Key Vault (Secrets:Store = KeyVault).
        if (string.Equals(configuration["Secrets:Store"], "KeyVault", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<ISecretStore, KeyVaultSecretStore>();
        }
        else
        {
            services.AddScoped<ISecretStore, DatabaseSecretStore>();
        }
        services.AddScoped<ISunatCredentials, SunatCredentialProvider>();

        // Consulta de RUC y DNI (ayuda al escribir el cliente). Sin token configurado, no consulta nada.
        services.Configure<DocumentQueryOptions>(configuration.GetSection(DocumentQueryOptions.Section));
        // Las rutas de consulta pueden contener documentos personales; no se registran las URL HTTP.
        services.AddHttpClient<IDocumentQuery, DecolectaDocumentQuery>(c => c.Timeout = Timeout.InfiniteTimeSpan).RemoveAllLoggers();
        services.AddHttpClient();
        // Comprobación de servicios externos: sin redirecciones ni registros de cada petición (solo importa si responden).
        services.AddHttpClient(ExternalServiceChecker.HttpCurrentClient, c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();

        // Sesión Izipay sin redirecciones ni registros HTTP; todavía no está conectada al checkout.
        services.Configure<IzipaySessionOptions>(configuration.GetSection(IzipaySessionOptions.Section));
        services.AddHttpClient<IzipaySessionClient>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<IIzipaySessionGateway>(sp => sp.GetRequiredService<IzipaySessionClient>());
        services.AddSingleton<IIzipayNotificationChecker, IzipayNotificationChecker>();
        services.AddSingleton(configuration.GetSection(IzipayCheckoutOptions.Section).Get<IzipayCheckoutOptions>() ?? new IzipayCheckoutOptions());
        services.AddSingleton(configuration.GetSection(PaymentReconciliationOptions.Section).Get<PaymentReconciliationOptions>() ?? new PaymentReconciliationOptions());

        // Los adaptadores de Culqi están limitados a pruebas y requieren habilitación explícita.
        services.Configure<CulqiOptions>(configuration.GetSection(CulqiOptions.Section));
        services.AddSingleton(configuration.GetSection(CheckoutOptions.Section).Get<CheckoutOptions>() ?? new CheckoutOptions());
        services.AddSingleton(configuration.GetSection(PaymentCardOptions.Section).Get<PaymentCardOptions>() ?? new PaymentCardOptions());
        services.AddSingleton(configuration.GetSection(AutomaticRenewalOptions.Section).Get<AutomaticRenewalOptions>() ?? new AutomaticRenewalOptions());
        services.AddSingleton(configuration.GetSection(TransferOptions.Section).Get<TransferOptions>() ?? new TransferOptions());
        services.AddHttpClient<CulqiClient>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<IOrderGateway>(sp => sp.GetRequiredService<CulqiClient>());
        services.AddTransient<IEventGateway>(sp => sp.GetRequiredService<CulqiClient>());
        services.AddTransient<IChargeGateway>(sp => sp.GetRequiredService<CulqiClient>());
        services.AddTransient<IRecurringChargeGateway>(sp => sp.GetRequiredService<CulqiClient>());
        services.AddHttpClient<CulqiCardClient>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<ICardGateway>(sp => sp.GetRequiredService<CulqiCardClient>());

        // Webhooks: solo direcciones públicas, sin redirecciones ni proxy (protección contra SSRF).
        services.Configure<WebhookOptions>(configuration.GetSection(WebhookOptions.Section));
        services.AddHttpClient<IWebhookSender, WebhookSender>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(WebhookSender.CreateHandler).RemoveAllLoggers();

        return services;
    }
}