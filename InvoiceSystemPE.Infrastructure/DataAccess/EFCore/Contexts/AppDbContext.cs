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
    public DbSet<Plan> Planes => Set<Plan>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Suscripcion> Suscripciones => Set<Suscripcion>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<CuentaUsuario> CuentasUsuarios => Set<CuentaUsuario>();
    public DbSet<TokenRefresco> TokensRefresco => Set<TokenRefresco>();
    public DbSet<Perfil> Perfiles => Set<Perfil>();
    public DbSet<PerfilPermiso> PerfilesPermisos => Set<PerfilPermiso>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    // Catálogos SUNAT (tablas maestras globales)
    public DbSet<Catalogo> Catalogos => Set<Catalogo>();
    public DbSet<CatalogoItem> CatalogosItems => Set<CatalogoItem>();
    public DbSet<ProductoSunat> ProductosSunat => Set<ProductoSunat>();
    public DbSet<Ubigeo> Ubigeos => Set<Ubigeo>();

    // Empresa
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<EmpresaCredencial> EmpresasCredenciales => Set<EmpresaCredencial>();
    public DbSet<EmpresaUsuario> EmpresasUsuarios => Set<EmpresaUsuario>();
    public DbSet<Serie> Series => Set<Serie>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Producto> Productos => Set<Producto>();

    // Emisión
    public DbSet<Comprobante> Comprobantes => Set<Comprobante>();
    public DbSet<ComprobanteItem> ComprobantesItems => Set<ComprobanteItem>();
    public DbSet<ComprobanteCuota> ComprobantesCuotas => Set<ComprobanteCuota>();
    public DbSet<ResumenDiario> ResumenesDiarios => Set<ResumenDiario>();
    public DbSet<ResumenDiarioDetalle> ResumenesDiariosDetalles => Set<ResumenDiarioDetalle>();
    public DbSet<ComunicacionBaja> ComunicacionesBaja => Set<ComunicacionBaja>();
    public DbSet<ComunicacionBajaDetalle> ComunicacionesBajaDetalles => Set<ComunicacionBajaDetalle>();
    public DbSet<EnvioSunat> EnviosSunat => Set<EnvioSunat>();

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

    /// <summary>Hijos que se borran con su padre: ítems y cuotas del comprobante, permisos del perfil.</summary>
    private static bool SeBorraConSuPadre(Type hijo, Type padre) =>
        (padre == typeof(Comprobante) && (hijo == typeof(ComprobanteItem) || hijo == typeof(ComprobanteCuota)))
        || (padre == typeof(Perfil) && hijo == typeof(PerfilPermiso));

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
        foreach (var entry in ChangeTracker.Entries<EntidadAuditable>())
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