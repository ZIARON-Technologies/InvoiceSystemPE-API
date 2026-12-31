using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.ConsultaDocumentos;
using InvoiceSystemPE.Infrastructure.Correo;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Interceptors;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Observabilidad;
using InvoiceSystemPE.Infrastructure.Pagos;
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

        // Una sola instancia por petición: quien fija la empresa (IControlEmpresaActual) y quien la lee (IEmpresaActual).
        services.AddScoped<EmpresaActual>();
        services.AddScoped<IControlEmpresaActual>(sp => sp.GetRequiredService<EmpresaActual>());
        services.AddScoped<IEmpresaActual>(sp => sp.GetRequiredService<EmpresaActual>());
        // La auditoría nueva se completa con la IP y el seguimiento de la solicitud al guardarse (cualquier repositorio).
        services.AddScoped<CompletarAuditoriaInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options.UseSqlServer(cadena).AddInterceptors(sp.GetRequiredService<CompletarAuditoriaInterceptor>()));

        // Catálogos SUNAT: tablas maestras (con caché) y su carga inicial.
        services.AddMemoryCache();
        services.AddScoped<ICatalogosSunat, CatalogosSunatRepository>();
        services.AddScoped<IProductosSunat, ProductosSunatRepository>();
        services.AddScoped<ICatalogosInitializer, CatalogosInitializer>();
        services.AddScoped<IPerfilesInitializer, PerfilesInitializer>();

        // Seguridad: usuarios, contraseñas y tokens de sesión.
        // La clave JWT se lee al primer uso: el Worker no la necesita y puede arrancar sin ella.
        services.AddSingleton(sp => OpcionesJwt.Crear(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<IHasherClave, HasherClave>();
        services.AddSingleton<IProtectorDatosSensibles, ProtectorDatosSensibles>();
        services.AddSingleton<IProtectorReferenciasTarjeta, ProtectorReferenciasTarjeta>();
        services.AddSingleton<IEmisorTokens, EmisorTokensJwt>();
        services.AddScoped<IRepositorioUsuarios, UsuariosRepository>();
        services.AddScoped<IRepositorioSeguridadCuenta, SeguridadCuentaRepository>();
        services.AddScoped<IRegistroAuditoria, RegistroAuditoriaRepository>();
        services.AddScoped<IVerificadorDependencias, VerificadorDependencias>();
        services.AddScoped<IVerificadorServiciosExternos, VerificadorServiciosExternos>();
        services.AddScoped<IRepositorioConsultaAuditoria, ConsultaAuditoriaRepository>();
        // Eventos técnicos (fallos, lentitud, errores del navegador): cola acotada y guardado en lotes en segundo plano.
        var observabilidad = configuration.GetSection(OpcionesObservabilidad.Seccion).Get<OpcionesObservabilidad>() ?? new OpcionesObservabilidad();
        observabilidad.Validar();
        services.AddSingleton(observabilidad);
        services.AddSingleton<ColaEventosTecnicos>();
        services.AddSingleton<IRegistroEventosTecnicos>(sp => sp.GetRequiredService<ColaEventosTecnicos>());
        services.AddSingleton<ILectorEventosTecnicos>(sp => sp.GetRequiredService<ColaEventosTecnicos>());
        services.AddHostedService<GrabadorEventosTecnicos>();
        // Fuera de una solicitud web (Worker, línea de comandos) no hay IP ni navegador; la WebAPI lo reemplaza.
        services.TryAddScoped<IClienteActual, ClienteSinSolicitud>();
        // Correo: plantillas por operación y medio de envío según Correo:Transporte (sin proveedor queda deshabilitado).
        services.AddSingleton(sp => OpcionesEnvioCorreo.Crear(configuration, sp.GetRequiredService<IHostEnvironment>().IsDevelopment()));
        services.AddSingleton<IPlantillasCorreo, PlantillasCorreo>();
        services.AddSingleton<IEnvioCorreo>(sp => sp.GetRequiredService<OpcionesEnvioCorreo>().Transporte switch
        {
            TransporteCorreo.CarpetaLocal => ActivatorUtilities.CreateInstance<EnvioCorreoCarpetaLocal>(sp),
            TransporteCorreo.Azure => ActivatorUtilities.CreateInstance<EnvioCorreoAzure>(sp, EnvioCorreoAzure.CrearCliente(sp.GetRequiredService<OpcionesEnvioCorreo>().Azure)),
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
        services.AddScoped<IRepositorioOrdenesContratacion, OrdenesContratacionRepository>();
        services.AddScoped<IRepositorioIntentosPago, IntentosPagoRepository>();
        services.AddScoped<IRepositorioPagosVerificados, PagosVerificadosRepository>();
        services.AddScoped<IRepositorioAplicacionPagos, AplicacionPagosRepository>();
        services.AddScoped<IRepositorioPermisosPlataforma, PermisosPlataformaRepository>();
        services.AddScoped<IRepositorioVouchersTransferencia, VouchersTransferenciaRepository>();
        services.AddScoped<IRepositorioEntidadesFinancieras, EntidadesFinancierasRepository>();
        services.AddScoped<IRepositorioPanelPlataforma, PanelPlataformaRepository>();
        services.AddScoped<IRepositorioSuscripciones, SuscripcionesRepository>();
        services.AddScoped<IRepositorioPlanesComerciales, PlanesComercialesRepository>();
        services.AddScoped<IRepositorioSolicitudesPlanPersonalizado, SolicitudesPlanPersonalizadoRepository>();
        services.AddScoped<IRepositorioCupones, CuponesRepository>();
        services.AddScoped<IRepositorioTarjetasPago, TarjetasPagoRepository>();
        services.AddScoped<IRepositorioAutorizacionesRenovacion, AutorizacionesRenovacionRepository>();
        services.AddScoped<IRepositorioReservasRenovacion, ReservasRenovacionRepository>();
        services.AddScoped<IRepositorioCredencialesEmpresa, CredencialesEmpresaRepository>();
        services.AddScoped<IUbigeos, UbigeosRepository>();

        // Emisión: series, comprobantes, archivos (XML y CDR) y credenciales SUNAT de cada empresa.
        services.AddScoped<IRepositorioSeries, SeriesRepository>();
        services.AddScoped<IRepositorioComprobantes, ComprobantesRepository>();
        services.AddScoped<IRepositorioGuiasRemision, GuiasRemisionRepository>();
        services.AddScoped<IRepositorioWebhooks, WebhooksRepository>();
        services.AddScoped<IRepositorioEnlacesCompartirComprobantes, EnlacesCompartirComprobantesRepository>();
        services.AddScoped<IRepositorioPanel, PanelRepository>();
        services.AddScoped<IRepositorioAvisosRenovacion, AvisosRenovacionRepository>();
        services.AddScoped<IRepositorioLotesSunat, LotesSunatRepository>();
        services.Configure<OpcionesAlmacenamiento>(configuration.GetSection(OpcionesAlmacenamiento.Seccion));
        services.AddSingleton<IAlmacenamientoArchivos, AlmacenamientoLocal>();
        services.Configure<OpcionesAnalisisArchivos>(configuration.GetSection(OpcionesAnalisisArchivos.Seccion));
        services.AddSingleton<IAnalizadorArchivos, AnalizadorClamAv>();
        services.AddScoped<IRepositorioDestinosTransferencia, DestinosTransferenciaRepository>();
        services.Configure<OpcionesCredencialesBeta>(configuration.GetSection(OpcionesCredencialesBeta.Seccion));
        services.Configure<OpcionesKeyVault>(configuration.GetSection(OpcionesKeyVault.Seccion));
        // Secretos de las empresas: cifrados en la base (por defecto) o en Key Vault (Secretos:Almacen = KeyVault).
        if (string.Equals(configuration["Secretos:Almacen"], "KeyVault", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IAlmacenSecretos, AlmacenSecretosKeyVault>();
        }
        else
        {
            services.AddScoped<IAlmacenSecretos, AlmacenSecretosBaseDatos>();
        }
        services.AddScoped<ICredencialesSunat, CredencialesSunatProvider>();

        // Consulta de RUC y DNI (ayuda al escribir el cliente). Sin token configurado, no consulta nada.
        services.Configure<OpcionesConsultaDocumentos>(configuration.GetSection(OpcionesConsultaDocumentos.Seccion));
        // Las rutas de consulta pueden contener documentos personales; no se registran las URL HTTP.
        services.AddHttpClient<IConsultaDocumentos, ConsultaDocumentosDecolecta>(c => c.Timeout = Timeout.InfiniteTimeSpan).RemoveAllLoggers();
        services.AddHttpClient();
        // Comprobación de servicios externos: sin redirecciones ni registros de cada petición (solo importa si responden).
        services.AddHttpClient(VerificadorServiciosExternos.ClienteHttp, c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();

        // Sesión Izipay sin redirecciones ni registros HTTP; todavía no está conectada al checkout.
        services.Configure<OpcionesSesionIzipay>(configuration.GetSection(OpcionesSesionIzipay.Seccion));
        services.AddHttpClient<ClienteSesionIzipay>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<IPasarelaSesionIzipay>(sp => sp.GetRequiredService<ClienteSesionIzipay>());
        services.AddSingleton<IVerificadorNotificacionIzipay, VerificadorNotificacionIzipay>();
        services.AddSingleton(configuration.GetSection(OpcionesCheckoutIzipay.Seccion).Get<OpcionesCheckoutIzipay>() ?? new OpcionesCheckoutIzipay());
        services.AddSingleton(configuration.GetSection(OpcionesConciliacionPagos.Seccion).Get<OpcionesConciliacionPagos>() ?? new OpcionesConciliacionPagos());

        // Los adaptadores de Culqi están limitados a pruebas y requieren habilitación explícita.
        services.Configure<OpcionesCulqi>(configuration.GetSection(OpcionesCulqi.Seccion));
        services.AddSingleton(configuration.GetSection(OpcionesCheckout.Seccion).Get<OpcionesCheckout>() ?? new OpcionesCheckout());
        services.AddSingleton(configuration.GetSection(OpcionesTarjetasPago.Seccion).Get<OpcionesTarjetasPago>() ?? new OpcionesTarjetasPago());
        services.AddSingleton(configuration.GetSection(OpcionesRenovacionAutomatica.Seccion).Get<OpcionesRenovacionAutomatica>() ?? new OpcionesRenovacionAutomatica());
        services.AddSingleton(configuration.GetSection(OpcionesTransferencia.Seccion).Get<OpcionesTransferencia>() ?? new OpcionesTransferencia());
        services.AddHttpClient<ClienteCulqi>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<IPasarelaOrdenes>(sp => sp.GetRequiredService<ClienteCulqi>());
        services.AddTransient<IPasarelaEventos>(sp => sp.GetRequiredService<ClienteCulqi>());
        services.AddTransient<IPasarelaCargos>(sp => sp.GetRequiredService<ClienteCulqi>());
        services.AddTransient<IPasarelaCargosRecurrentes>(sp => sp.GetRequiredService<ClienteCulqi>());
        services.AddHttpClient<ClienteTarjetasCulqi>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddTransient<IPasarelaTarjetas>(sp => sp.GetRequiredService<ClienteTarjetasCulqi>());

        // Webhooks: solo direcciones públicas, sin redirecciones ni proxy (protección contra SSRF).
        services.Configure<OpcionesWebhooks>(configuration.GetSection(OpcionesWebhooks.Seccion));
        services.AddHttpClient<IEnvioWebhooks, EnvioWebhooks>(c => c.Timeout = Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(EnvioWebhooks.CrearManejador).RemoveAllLoggers();

        return services;
    }
}