using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <param name="options">Opciones del contexto.</param>
/// <param name="empresaActual">Empresa activa para el filtro de los datos de cada empresa.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options, IEmpresaActual empresaActual) : DbContext(options)
{
    // Plataforma
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Plan> Planes
    {
        get
        {
            return Set<Plan>();
        }
    }

    /// <summary>Beneficios comerciales de los planes.</summary>
    public DbSet<PlanBeneficio> PlanesBeneficios
    {
        get
        {
            return Set<PlanBeneficio>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Cuenta> Cuentas
    {
        get
        {
            return Set<Cuenta>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Suscripcion> Suscripciones
    {
        get
        {
            return Set<Suscripcion>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Usuario> Usuarios
    {
        get
        {
            return Set<Usuario>();
        }
    }

    /// <summary>Desafíos de segundo factor pendientes entre la contraseña y la sesión.</summary>
    public DbSet<DesafioMfa> DesafiosMfa
    {
        get
        {
            return Set<DesafioMfa>();
        }
    }

    /// <summary>Hashes de los códigos de recuperación MFA.</summary>
    public DbSet<CodigoRecuperacionMfa> CodigosRecuperacionMfa
    {
        get
        {
            return Set<CodigoRecuperacionMfa>();
        }
    }

    /// <summary>Contraseñas que cada usuario ya usó (solo hash).</summary>
    public DbSet<ClaveAnterior> ClavesAnteriores
    {
        get
        {
            return Set<ClaveAnterior>();
        }
    }

    /// <summary>Códigos de verificación de un solo uso (solo hash).</summary>
    public DbSet<CodigoVerificacion> CodigosVerificacion
    {
        get
        {
            return Set<CodigoVerificacion>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<CuentaUsuario> CuentasUsuarios
    {
        get
        {
            return Set<CuentaUsuario>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<TokenRefresco> TokensRefresco
    {
        get
        {
            return Set<TokenRefresco>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Perfil> Perfiles
    {
        get
        {
            return Set<Perfil>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<PerfilPermiso> PerfilesPermisos
    {
        get
        {
            return Set<PerfilPermiso>();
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
    public DbSet<Auditoria> Auditorias
    {
        get
        {
            return Set<Auditoria>();
        }
    }

    // Catálogos SUNAT (tablas maestras globales)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Catalogo> Catalogos
    {
        get
        {
            return Set<Catalogo>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<CatalogoItem> CatalogosItems
    {
        get
        {
            return Set<CatalogoItem>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ProductoSunat> ProductosSunat
    {
        get
        {
            return Set<ProductoSunat>();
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
    public DbSet<Empresa> Empresas
    {
        get
        {
            return Set<Empresa>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<EmpresaCredencial> EmpresasCredenciales
    {
        get
        {
            return Set<EmpresaCredencial>();
        }
    }

    /// <summary>Secretos cifrados (clave SOL y certificado de cada empresa).</summary>
    public DbSet<Secreto> Secretos
    {
        get
        {
            return Set<Secreto>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<EmpresaUsuario> EmpresasUsuarios
    {
        get
        {
            return Set<EmpresaUsuario>();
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
    public DbSet<WebhookEntrega> WebhooksEntregas
    {
        get
        {
            return Set<WebhookEntrega>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Serie> Series
    {
        get
        {
            return Set<Serie>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Cliente> Clientes
    {
        get
        {
            return Set<Cliente>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Producto> Productos
    {
        get
        {
            return Set<Producto>();
        }
    }

    // Emisión
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<Comprobante> Comprobantes
    {
        get
        {
            return Set<Comprobante>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ComprobanteItem> ComprobantesItems
    {
        get
        {
            return Set<ComprobanteItem>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ComprobanteCuota> ComprobantesCuotas
    {
        get
        {
            return Set<ComprobanteCuota>();
        }
    }

    /// <summary>Anticipos descontados en las facturas finales.</summary>
    public DbSet<ComprobanteAnticipo> ComprobantesAnticipos
    {
        get
        {
            return Set<ComprobanteAnticipo>();
        }
    }

    /// <summary>Guías de Remisión Electrónica remitente y transportista.</summary>
    public DbSet<GuiaRemision> GuiasRemision
    {
        get
        {
            return Set<GuiaRemision>();
        }
    }

    /// <summary>Bienes trasladados por las guías electrónicas.</summary>
    public DbSet<GuiaRemisionItem> GuiasRemisionItems
    {
        get
        {
            return Set<GuiaRemisionItem>();
        }
    }

    /// <summary>Documentos relacionados a las guías electrónicas.</summary>
    public DbSet<GuiaRemisionDocumento> GuiasRemisionDocumentos
    {
        get
        {
            return Set<GuiaRemisionDocumento>();
        }
    }

    /// <summary>Enlaces públicos temporales y revocables para compartir comprobantes.</summary>
    public DbSet<EnlaceCompartirComprobante> EnlacesCompartirComprobantes
    {
        get
        {
            return Set<EnlaceCompartirComprobante>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ResumenDiario> ResumenesDiarios
    {
        get
        {
            return Set<ResumenDiario>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ResumenDiarioDetalle> ResumenesDiariosDetalles
    {
        get
        {
            return Set<ResumenDiarioDetalle>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ComunicacionBaja> ComunicacionesBaja
    {
        get
        {
            return Set<ComunicacionBaja>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<ComunicacionBajaDetalle> ComunicacionesBajaDetalles
    {
        get
        {
            return Set<ComunicacionBajaDetalle>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DbSet<EnvioSunat> EnviosSunat
    {
        get
        {
            return Set<EnvioSunat>();
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="configurationBuilder">Valor de entrada 'configurationBuilder'.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Política solicitada: todas las cadenas persistidas usan varchar salvo una configuración explícita futura.
        configurationBuilder.Properties<string>().AreUnicode(false);

        // Importes en soles/dólares con 2 decimales, salvo que la configuración de la entidad indique otra precisión.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="modelBuilder">Valor de entrada 'modelBuilder'.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Nada se borra en cascada, salvo lo que la configuración de la entidad marque de forma explícita.
            foreach (var fk in entityType.GetForeignKeys().Where(fk => !fk.IsOwnership && fk.DeleteBehavior == DeleteBehavior.Cascade
                         && !SeBorraConSuPadre(fk.DeclaringEntityType.ClrType, fk.PrincipalEntityType.ClrType)))
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }

            // Aislamiento entre empresas: filtro automático en toda entidad que pertenece a una empresa.
            if (typeof(IPerteneceAEmpresa).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(CrearFiltroEmpresa(entityType.ClrType));
            }
        }
    }

    /// <summary>
    /// Hijos que se borran con su padre: ítems y cuotas del comprobante, permisos del perfil.
    /// </summary>
    /// <param name="hijo">Valor de entrada 'hijo'.</param>
    /// <param name="padre">Valor de entrada 'padre'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static bool SeBorraConSuPadre(Type hijo, Type padre)
    {
        return (padre == typeof(Comprobante) && (hijo == typeof(ComprobanteItem) || hijo == typeof(ComprobanteCuota) || hijo == typeof(ComprobanteAnticipo)))
        || (padre == typeof(GuiaRemision) && (hijo == typeof(GuiaRemisionItem) || hijo == typeof(GuiaRemisionDocumento)))
        || (padre == typeof(Webhook) && hijo == typeof(WebhookEntrega))
        || (padre == typeof(Perfil) && hijo == typeof(PerfilPermiso));
    }

    /// <summary>
    /// e => SinFiltro || e.EmpresaId == EmpresaActualId (si no hay empresa activa, no devuelve nada).
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private LambdaExpression CrearFiltroEmpresa(Type tipo)
    {
        var e = Expression.Parameter(tipo, "e");
        var contexto = Expression.Constant(this);
        var sinFiltro = Expression.Property(contexto, nameof(SinFiltroEmpresa));
        var empresaId = Expression.Convert(Expression.Property(e, nameof(IPerteneceAEmpresa.EmpresaId)), typeof(int?));
        var actual = Expression.Property(contexto, nameof(EmpresaActualId));

        return Expression.Lambda(Expression.OrElse(sinFiltro, Expression.Equal(empresaId, actual)), e);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? EmpresaActualId
    {
        get
        {
            return empresaActual.EmpresaId;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool SinFiltroEmpresa
    {
        get
        {
            return empresaActual.SinFiltro;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="acceptAllChangesOnSuccess">Valor de entrada 'acceptAllChangesOnSuccess'.</param>
    /// <returns>El resultado de la operación.</returns>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        CompletarAuditoria();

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
        CompletarAuditoria();

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    private void CompletarAuditoria()
    {
        var ahora = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntidadAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreadoEl = ahora;
            }
            else
            {
                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.ModificadoEl = ahora;
                    entry.Property(x => x.CreadoEl).IsModified = false;
                    entry.Property(x => x.CreadoPor).IsModified = false;
                }
            }
        }
    }
}