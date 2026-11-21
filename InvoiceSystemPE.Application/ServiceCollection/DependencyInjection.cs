using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Application.Productos;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Application.Webhooks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvoiceSystemPE.Application.ServiceCollection;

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
        services.TryAddSingleton(new OpcionesSesion());
        // Valores por defecto para procesos sin esas secciones (Worker); la API registra después las de su configuración.
        services.TryAddSingleton(new OpcionesCorreo());
        services.TryAddSingleton(new OpcionesMfa());
        services.TryAddSingleton(new OpcionesSeguridadCuenta());
        services.TryAddSingleton(new OpcionesEmision());
        services.TryAddSingleton(new OpcionesCompartirComprobantes());
        services.AddScoped<IAutenticacionService, AutenticacionService>();
        services.AddScoped<IMiPerfilService, MiPerfilService>();
        services.AddScoped<ISeguridadCuentaService, SeguridadCuentaService>();
        services.AddScoped<IAvisosSeguridad, AvisosSeguridad>();
        services.AddScoped<IEmpresasService, EmpresasService>();
        services.AddScoped<ICredencialesEmpresaService, CredencialesEmpresaService>();
        services.AddScoped<ISeguridadService, SeguridadService>();
        services.AddScoped<ISoporteCuentasService, SoporteCuentasService>();
        services.AddScoped<IClientesService, ClientesService>();
        services.AddScoped<IProductosService, ProductosService>();
        services.AddScoped<IApiKeysService, ApiKeysService>();
        services.AddScoped<ISuscripcionesService, SuscripcionesService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IComprobantesService, ComprobantesService>();
        services.AddScoped<IGuiasRemisionService, GuiasRemisionService>();
        services.AddScoped<IWebhooksService, WebhooksService>();
        services.AddScoped<IProcesadorWebhooks, ProcesadorWebhooks>();
        services.AddScoped<IPublicadorWebhooks, PublicadorWebhooks>();
        services.AddScoped<IDescargasMasivasService, DescargasMasivasService>();
        services.AddScoped<ICorreoComprobantesService, CorreoComprobantesService>();
        services.AddScoped<ICompartirComprobantesService, CompartirComprobantesService>();
        services.AddScoped<IPanelService, PanelService>();
        services.AddScoped<IAlertasCorreoService, AlertasCorreoService>();
        services.AddScoped<IEnvioComprobantes, EnvioComprobantes>();
        services.AddScoped<ILotesSunatService, LotesSunatService>();
        services.AddScoped<IProcesadorLotesSunat, ProcesadorLotesSunat>();

        return services;
    }
}