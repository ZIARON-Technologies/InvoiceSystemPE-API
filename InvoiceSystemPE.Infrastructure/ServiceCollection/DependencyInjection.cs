using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.ConsultaDocumentos;
using InvoiceSystemPE.Infrastructure.Correo;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Secrets;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.Infrastructure.Storage;
using InvoiceSystemPE.Infrastructure.Verificacion;
using InvoiceSystemPE.Infrastructure.Webhooks;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace InvoiceSystemPE.Infrastructure.ServiceCollection;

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
        var cadena = configuration.GetConnectionString("Default");

        services.AddScoped<EmpresaActual>();
        services.AddScoped<IEmpresaActual>(sp => sp.GetRequiredService<EmpresaActual>());
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(cadena));

        // Catálogos SUNAT: tablas maestras (con caché) y su carga inicial.
        services.AddMemoryCache();
        services.AddScoped<ICatalogosSunat, CatalogosSunatRepository>();
        services.AddScoped<IProductosSunat, ProductosSunatRepository>();
        services.AddScoped<CatalogosInitializer>();

        // Seguridad: usuarios, contraseñas y tokens de sesión.
        // La clave JWT se lee al primer uso: el Worker no la necesita y puede arrancar sin ella.
        services.AddSingleton(sp => OpcionesJwt.Crear(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<IHasherClave, HasherClave>();
        services.AddSingleton<IProtectorDatosSensibles, ProtectorDatosSensibles>();
        services.AddSingleton<IEmisorTokens, EmisorTokensJwt>();
        services.AddScoped<IRepositorioUsuarios, UsuariosRepository>();
        services.AddScoped<IRepositorioSeguridadCuenta, SeguridadCuentaRepository>();
        services.AddScoped<IRegistroAuditoria, RegistroAuditoriaRepository>();
        // Fuera de una solicitud web (Worker, línea de comandos) no hay IP ni navegador; la WebAPI lo reemplaza.
        services.TryAddScoped<IClienteActual, ClienteSinSolicitud>();
        // Correo: plantillas por operación y medio de envío según Correo:Transporte (sin proveedor queda deshabilitado).
        services.AddSingleton(sp => OpcionesEnvioCorreo.Crear(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<PlantillasCorreo>();
        services.AddSingleton<IEnvioCorreo>(sp => sp.GetRequiredService<OpcionesEnvioCorreo>().Transporte switch
        {
            TransporteCorreo.CarpetaLocal => ActivatorUtilities.CreateInstance<EnvioCorreoCarpetaLocal>(sp),
            _ => ActivatorUtilities.CreateInstance<EnvioCorreoDeshabilitado>(sp)
        });
        services.AddSingleton<IServicioCorreo, ServicioCorreo>();
        // Verificación por teléfono (SMS, llamada, WhatsApp), solo como respaldo: sin proveedor queda deshabilitada.
        services.AddSingleton<IServicioVerificacion, VerificacionDeshabilitada>();
        services.AddScoped<IRepositorioEmpresas, EmpresasRepository>();
        services.AddScoped<IRepositorioSeguridad, SeguridadRepository>();
        services.AddScoped<IRepositorioClientes, ClientesRepository>();
        services.AddScoped<IRepositorioProductos, ProductosRepository>();
        services.AddScoped<IRepositorioApiKeys, ApiKeysRepository>();
        services.AddScoped<IRepositorioSuscripciones, SuscripcionesRepository>();
        services.AddScoped<IRepositorioCredencialesEmpresa, CredencialesEmpresaRepository>();
        services.AddScoped<IUbigeos, UbigeosRepository>();

        // Emisión: series, comprobantes, archivos (XML y CDR) y credenciales SUNAT de cada empresa.
        services.AddScoped<IRepositorioSeries, SeriesRepository>();
        services.AddScoped<IRepositorioComprobantes, ComprobantesRepository>();
        services.AddScoped<IRepositorioGuiasRemision, GuiasRemisionRepository>();
        services.AddScoped<IRepositorioWebhooks, WebhooksRepository>();
        services.AddScoped<IRepositorioEnlacesCompartirComprobantes, EnlacesCompartirComprobantesRepository>();
        services.AddScoped<IRepositorioPanel, PanelRepository>();
        services.AddScoped<IRepositorioLotesSunat, LotesSunatRepository>();
        services.Configure<OpcionesAlmacenamiento>(configuration.GetSection(OpcionesAlmacenamiento.Seccion));
        services.AddSingleton<IAlmacenamientoArchivos, AlmacenamientoLocal>();
        services.Configure<OpcionesCredencialesBeta>(configuration.GetSection(OpcionesCredencialesBeta.Seccion));
        services.Configure<OpcionesKeyVault>(configuration.GetSection(OpcionesKeyVault.Seccion));
        services.AddSingleton<IAlmacenSecretos, AlmacenSecretosKeyVault>();
        services.AddScoped<ICredencialesSunat, CredencialesSunatProvider>();

        // Consulta de RUC y DNI (ayuda al escribir el cliente). Sin token configurado, no consulta nada.
        services.Configure<OpcionesConsultaDocumentos>(configuration.GetSection(OpcionesConsultaDocumentos.Seccion));
        services.AddHttpClient<IConsultaDocumentos, ConsultaDocumentosDecolecta>(c => c.Timeout = Timeout.InfiniteTimeSpan);
        services.AddHttpClient();

        // Webhooks: solo direcciones públicas, sin redirecciones ni proxy (protección contra SSRF).
        services.Configure<OpcionesWebhooks>(configuration.GetSection(OpcionesWebhooks.Seccion));
        services.AddHttpClient<IEnvioWebhooks, EnvioWebhooks>(c => c.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(EnvioWebhooks.CrearManejador);

        return services;
    }
}