using System.Linq.Expressions;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

public class AppDbContext : DbContext
{
    private readonly IEmpresaActual _empresaActual;

    public AppDbContext(DbContextOptions<AppDbContext> options, IEmpresaActual empresaActual) : base(options)
    {
        _empresaActual = empresaActual;
    }

    // Plataforma
    public DbSet<PlanEntity> Planes => Set<PlanEntity>();
    public DbSet<CuentaEntity> Cuentas => Set<CuentaEntity>();
    public DbSet<SuscripcionEntity> Suscripciones => Set<SuscripcionEntity>();
    public DbSet<UsuarioEntity> Usuarios => Set<UsuarioEntity>();
    public DbSet<CuentaUsuarioEntity> CuentasUsuarios => Set<CuentaUsuarioEntity>();
    public DbSet<ApiKeyEntity> ApiKeys => Set<ApiKeyEntity>();
    public DbSet<AuditoriaEntity> Auditorias => Set<AuditoriaEntity>();

    // Catálogos SUNAT (tablas maestras globales)
    public DbSet<CatalogoEntity> Catalogos => Set<CatalogoEntity>();
    public DbSet<CatalogoItemEntity> CatalogosItems => Set<CatalogoItemEntity>();
    public DbSet<ProductoSunatEntity> ProductosSunat => Set<ProductoSunatEntity>();

    // Empresa
    public DbSet<EmpresaEntity> Empresas => Set<EmpresaEntity>();
    public DbSet<EmpresaCredencialEntity> EmpresasCredenciales => Set<EmpresaCredencialEntity>();
    public DbSet<EmpresaUsuarioEntity> EmpresasUsuarios => Set<EmpresaUsuarioEntity>();
    public DbSet<SerieEntity> Series => Set<SerieEntity>();
    public DbSet<ClienteEntity> Clientes => Set<ClienteEntity>();
    public DbSet<ProductoEntity> Productos => Set<ProductoEntity>();

    // Emisión
    public DbSet<ComprobanteEntity> Comprobantes => Set<ComprobanteEntity>();
    public DbSet<ComprobanteItemEntity> ComprobantesItems => Set<ComprobanteItemEntity>();
    public DbSet<ComprobanteCuotaEntity> ComprobantesCuotas => Set<ComprobanteCuotaEntity>();
    public DbSet<ResumenDiarioEntity> ResumenesDiarios => Set<ResumenDiarioEntity>();
    public DbSet<ResumenDiarioDetalleEntity> ResumenesDiariosDetalles => Set<ResumenDiarioDetalleEntity>();
    public DbSet<ComunicacionBajaEntity> ComunicacionesBaja => Set<ComunicacionBajaEntity>();
    public DbSet<ComunicacionBajaDetalleEntity> ComunicacionesBajaDetalles => Set<ComunicacionBajaDetalleEntity>();
    public DbSet<EnvioSunatEntity> EnviosSunat => Set<EnvioSunatEntity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Importes en soles/dólares con 2 decimales, salvo que la configuración de la entidad indique otra precisión.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(AssemblyReference.Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Nada se borra en cascada, salvo lo que la configuración de la entidad marque de forma explícita.
            foreach (var fk in entityType.GetForeignKeys().Where(fk => !fk.IsOwnership && fk.DeleteBehavior == DeleteBehavior.Cascade
                         && !EsHijoDeComprobante(fk.DeclaringEntityType.ClrType, fk.PrincipalEntityType.ClrType)))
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

    private static bool EsHijoDeComprobante(Type hijo, Type padre) =>
        padre == typeof(ComprobanteEntity) && (hijo == typeof(ComprobanteItemEntity) || hijo == typeof(ComprobanteCuotaEntity));

    /// <summary>e => SinFiltro || e.EmpresaId == EmpresaActualId (si no hay empresa activa, no devuelve nada).</summary>
    private LambdaExpression CrearFiltroEmpresa(Type tipo)
    {
        var e = Expression.Parameter(tipo, "e");
        var contexto = Expression.Constant(this);
        var sinFiltro = Expression.Property(contexto, nameof(SinFiltroEmpresa));
        var empresaId = Expression.Convert(Expression.Property(e, nameof(IPerteneceAEmpresa.EmpresaId)), typeof(int?));
        var actual = Expression.Property(contexto, nameof(EmpresaActualId));
        return Expression.Lambda(Expression.OrElse(sinFiltro, Expression.Equal(empresaId, actual)), e);
    }

    public int? EmpresaActualId => _empresaActual.EmpresaId;
    public bool SinFiltroEmpresa => _empresaActual.SinFiltro;

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        CompletarAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        CompletarAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void CompletarAuditoria()
    {
        var ahora = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreadoEl = ahora;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.ModificadoEl = ahora;
                entry.Property(x => x.CreadoEl).IsModified = false;
                entry.Property(x => x.CreadoPor).IsModified = false;
            }
        }
    }
}
