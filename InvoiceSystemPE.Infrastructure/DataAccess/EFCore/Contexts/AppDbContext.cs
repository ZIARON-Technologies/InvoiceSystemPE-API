using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <param name="options">Opciones del contexto.</param>
/// <param name="currentCompany">Empresa activa para el filtro de los datos de cada empresa.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentCompany currentCompany) : DbContext(options)
{
    // Plataforma
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<SubscriptionPlan> Plans
    {
        get
        {
            return Set<SubscriptionPlan>();
        }
    }

    /// <summary>Beneficios comerciales de los planes.</summary>
    public DbSet<PlanBenefit> BenefitPlans
    {
        get
        {
            return Set<PlanBenefit>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Account> Accounts
    {
        get
        {
            return Set<Account>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Subscription> Subscriptions
    {
        get
        {
            return Set<Subscription>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<AppUser> Users
    {
        get
        {
            return Set<AppUser>();
        }
    }

    /// <summary>Desafíos de segundo factor pendientes entre la contraseña y la sesión.</summary>
    public DbSet<MfaChallenge> MfaChallenges
    {
        get
        {
            return Set<MfaChallenge>();
        }
    }

    /// <summary>Hashes de los códigos de recuperación MFA.</summary>
    public DbSet<MfaRecoveryCode> MfaRecoveryCodes
    {
        get
        {
            return Set<MfaRecoveryCode>();
        }
    }

    /// <summary>Contraseñas que cada usuario ya usó (solo hash).</summary>
    public DbSet<PasswordHistory> PreviousPasswords
    {
        get
        {
            return Set<PasswordHistory>();
        }
    }

    /// <summary>Códigos de verificación de un solo uso (solo hash).</summary>
    public DbSet<VerificationCode> VerificationCodes
    {
        get
        {
            return Set<VerificationCode>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<AccountUser> UserAccounts
    {
        get
        {
            return Set<AccountUser>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<RefreshToken> RefreshTokens
    {
        get
        {
            return Set<RefreshToken>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Role> Roles
    {
        get
        {
            return Set<Role>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<RolePermission> RolePermissions
    {
        get
        {
            return Set<RolePermission>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ApiKey> ApiKeys
    {
        get
        {
            return Set<ApiKey>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<AuditLog> Audits
    {
        get
        {
            return Set<AuditLog>();
        }
    }

    // Catálogos SUNAT (tablas maestras globales)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<SunatCatalog> Catalogs
    {
        get
        {
            return Set<SunatCatalog>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<SunatCatalogItem> ItemCatalogs
    {
        get
        {
            return Set<SunatCatalogItem>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<SunatProduct> SunatProducts
    {
        get
        {
            return Set<SunatProduct>();
        }
    }

    /// <summary>
    /// Códigos de retorno de SUNAT (tabla maestra global).
    /// </summary>
    public DbSet<SunatResponseCode> SunatResponseCodes
    {
        get
        {
            return Set<SunatResponseCode>();
        }
    }

    /// <summary>
    /// Grupos de permisos de empresa.
    /// </summary>
    public DbSet<PermissionGroup> PermissionGroups
    {
        get
        {
            return Set<PermissionGroup>();
        }
    }

    /// <summary>
    /// Permisos que se pueden dar a un perfil de empresa.
    /// </summary>
    public DbSet<Permission> Permissions
    {
        get
        {
            return Set<Permission>();
        }
    }

    /// <summary>
    /// Perfiles predefinidos que se copian a cada cuenta nueva.
    /// </summary>
    public DbSet<RoleTemplate> RoleTemplates
    {
        get
        {
            return Set<RoleTemplate>();
        }
    }

    /// <summary>
    /// Permisos de los perfiles predefinidos.
    /// </summary>
    public DbSet<RoleTemplatePermission> RoleTemplatePermissions
    {
        get
        {
            return Set<RoleTemplatePermission>();
        }
    }

    /// <summary>
    /// Traducciones de los planes.
    /// </summary>
    public DbSet<PlanTranslation> PlanTranslations
    {
        get
        {
            return Set<PlanTranslation>();
        }
    }

    /// <summary>
    /// Idiomas disponibles para los textos.
    /// </summary>
    public DbSet<Language> Languages
    {
        get
        {
            return Set<Language>();
        }
    }

    /// <summary>
    /// Textos de la aplicación por clave.
    /// </summary>
    public DbSet<TextEntry> TextEntries
    {
        get
        {
            return Set<TextEntry>();
        }
    }

    /// <summary>
    /// Contenido de cada texto por idioma.
    /// </summary>
    public DbSet<TextTranslation> TextTranslations
    {
        get
        {
            return Set<TextTranslation>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Ubigeo> Ubigeos
    {
        get
        {
            return Set<Ubigeo>();
        }
    }

    // Empresa
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Company> Companies
    {
        get
        {
            return Set<Company>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<CompanyCredential> CredentialCompanies
    {
        get
        {
            return Set<CompanyCredential>();
        }
    }

    /// <summary>Secretos cifrados (clave SOL y certificado de cada empresa).</summary>
    public DbSet<Secret> Secrets
    {
        get
        {
            return Set<Secret>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<CompanyUser> UserCompanies
    {
        get
        {
            return Set<CompanyUser>();
        }
    }

    /// <summary>Suscripciones de eventos para integraciones externas de la empresa.</summary>
    public DbSet<Webhook> Webhooks
    {
        get
        {
            return Set<Webhook>();
        }
    }

    /// <summary>Historial de entregas e intentos de los webhooks.</summary>
    public DbSet<WebhookDelivery> DeliveriesWebhooks
    {
        get
        {
            return Set<WebhookDelivery>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<DocumentSeries> Series
    {
        get
        {
            return Set<DocumentSeries>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Customer> Customers
    {
        get
        {
            return Set<Customer>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Product> Products
    {
        get
        {
            return Set<Product>();
        }
    }

    // Emisión
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Document> Documents
    {
        get
        {
            return Set<Document>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<DocumentLine> ItemDocuments
    {
        get
        {
            return Set<DocumentLine>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<DocumentInstallment> InstallmentDocuments
    {
        get
        {
            return Set<DocumentInstallment>();
        }
    }

    /// <summary>Anticipos descontados en las facturas finales.</summary>
    public DbSet<DocumentPrepayment> PrepaymentDocuments
    {
        get
        {
            return Set<DocumentPrepayment>();
        }
    }

    /// <summary>Guías de Remisión Electrónica remitente y transportista.</summary>
    public DbSet<DespatchAdvice> DespatchAdvices
    {
        get
        {
            return Set<DespatchAdvice>();
        }
    }

    /// <summary>Bienes trasladados por las guías electrónicas.</summary>
    public DbSet<DespatchAdviceLine> ItemDespatchAdvices
    {
        get
        {
            return Set<DespatchAdviceLine>();
        }
    }

    /// <summary>Documentos relacionados a las guías electrónicas.</summary>
    public DbSet<DespatchAdviceRelatedDocument> DocumentDespatchAdvices
    {
        get
        {
            return Set<DespatchAdviceRelatedDocument>();
        }
    }

    /// <summary>Enlaces públicos temporales y revocables para compartir comprobantes.</summary>
    public DbSet<DocumentShareLink> LinksShareDocuments
    {
        get
        {
            return Set<DocumentShareLink>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<DailySummary> DailySummaries
    {
        get
        {
            return Set<DailySummary>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<DailySummaryLine> DailySummariesDetails
    {
        get
        {
            return Set<DailySummaryLine>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<VoidingCommunication> VoidingCommunications
    {
        get
        {
            return Set<VoidingCommunication>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<VoidingCommunicationLine> VoidingCommunicationDetails
    {
        get
        {
            return Set<VoidingCommunicationLine>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<SunatSubmission> SunatSubmissions
    {
        get
        {
            return Set<SunatSubmission>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="configurationBuilder">Valor de entrada 'configurationBuilder'.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todas las cadenas persistidas usan varchar con intercalación UTF-8 (nunca nvarchar), salvo una configuración explícita futura.
        configurationBuilder.Properties<string>().AreUnicode(false).UseCollation(DatabaseCollation);

        // Importes en soles/dólares con 2 decimales, salvo que la configuración de la entidad indique otra precisión.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    /// <summary>
    /// Intercalación de la base: Latin1 sin distinguir mayúsculas y con UTF-8 en varchar, para guardar cualquier texto sin nvarchar.
    /// </summary>
    public const string DatabaseCollation = "Latin1_General_100_CI_AS_SC_UTF8";

    /// <summary>
    /// Prefijo que EF Core da por defecto a los índices.
    /// </summary>
    private const string IndexPrefix = "IX_";

    /// <summary>
    /// Prefijo de los índices únicos según la nomenclatura de la base.
    /// </summary>
    private const string UniqueIndexPrefix = "UX_";

    /// <summary>
    /// Arma el modelo: configuraciones de cada entidad, intercalación, borrado restringido, filtro por empresa y nombres de índices.
    /// </summary>
    /// <param name="modelBuilder">Constructor del modelo.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation(DatabaseCollation);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Nada se borra en cascada, salvo lo que la configuración de la entidad marque de forma explícita.
            foreach (var fk in entityType.GetForeignKeys().Where(fk => !fk.IsOwnership && fk.DeleteBehavior == DeleteBehavior.Cascade
                         && !DeletesWithParent(fk.DeclaringEntityType.ClrType, fk.PrincipalEntityType.ClrType)))
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }

            // Aislamiento entre empresas: filtro automático en toda entidad que pertenece a una empresa.
            if (typeof(ICompanyOwned).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(CreateCompanyFilter(entityType.ClrType));
            }

            // Nomenclatura de la base (decisión 30): los índices únicos llevan el prefijo UX_ en lugar de IX_.
            foreach (var index in entityType.GetIndexes().Where(index => index.IsUnique))
            {
                var name = index.GetDatabaseName();
                if (name is not null && name.StartsWith(IndexPrefix, StringComparison.Ordinal))
                {
                    index.SetDatabaseName(UniqueIndexPrefix + name[IndexPrefix.Length..]);
                }
            }
        }
    }

    /// <summary>
    /// Hijos que se borran con su padre: ítems y cuotas del comprobante, permisos del perfil.
    /// </summary>
    /// <param name="child">Valor de entrada 'child'.</param>
    /// <param name="parent">Valor de entrada 'parent'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static bool DeletesWithParent(Type child, Type parent)
    {
        return (parent == typeof(Document) && (child == typeof(DocumentLine) || child == typeof(DocumentInstallment) || child == typeof(DocumentPrepayment)))
        || (parent == typeof(DespatchAdvice) && (child == typeof(DespatchAdviceLine) || child == typeof(DespatchAdviceRelatedDocument)))
        || (parent == typeof(Webhook) && child == typeof(WebhookDelivery))
        || (parent == typeof(Role) && child == typeof(RolePermission));
    }

    /// <summary>
    /// e => WithoutFilter || e.CompanyId == CurrentCompanyId (si no hay empresa activa, no devuelve nada).
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <returns>El resultado de la operación.</returns>
    private LambdaExpression CreateCompanyFilter(Type type)
    {
        var e = Expression.Parameter(type, "e");
        var context = Expression.Constant(this);
        var withoutFilter = Expression.Property(context, nameof(WithoutCompanyFilter));
        var companyId = Expression.Convert(Expression.Property(e, nameof(ICompanyOwned.CompanyId)), typeof(int?));
        var current = Expression.Property(context, nameof(CurrentCompanyId));

        return Expression.Lambda(Expression.OrElse(withoutFilter, Expression.Equal(companyId, current)), e);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? CurrentCompanyId
    {
        get
        {
            return currentCompany.CompanyId;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool WithoutCompanyFilter
    {
        get
        {
            return currentCompany.WithoutFilter;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Valor de entrada 'acceptAllChangesOnSuccess'.</param>
    /// <returns>El resultado de la operación.</returns>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        CompleteAudit();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Valor de entrada 'acceptAllChangesOnSuccess'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        CompleteAudit();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    private void CompleteAudit()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }
            else
            {
                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.ModifiedAt = now;
                    entry.Property(x => x.CreatedAt).IsModified = false;
                    entry.Property(x => x.CreatedBy).IsModified = false;
                }
            }
        }
    }
}