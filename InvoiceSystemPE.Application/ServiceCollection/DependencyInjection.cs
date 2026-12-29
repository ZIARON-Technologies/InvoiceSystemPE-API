using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Catalogos;
using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Application.Monitoreo;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Application.Productos;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Application.Trazabilidad;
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
        services.TryAddSingleton(new OpcionesPrueba());
        // Valores por defecto para procesos sin esas secciones (Worker); la API registra después las de su configuración.
        services.TryAddSingleton(new OpcionesCorreo());
        services.TryAddSingleton(new OpcionesMfa());
        services.TryAddSingleton(new OpcionesSeguridadCuenta());
        services.TryAddSingleton(new OpcionesEmision());
        services.TryAddSingleton(new OpcionesCompartirComprobantes());
        services.AddScoped<IEstadoServicioService, EstadoServicioService>();
        services.AddScoped<ICatalogosConsultaService, CatalogosConsultaService>();
        services.AddScoped<IHistorialClaves, HistorialClaves>();
        services.AddScoped<IAutenticacionService, AutenticacionService>();
        services.AddScoped<IConsultaAuditoriaService, ConsultaAuditoriaService>();
        services.AddSingleton<IErroresClienteService, ErroresClienteService>();
        services.AddScoped<IMiPerfilService, MiPerfilService>();
        services.AddScoped<ISeguridadCuentaService, SeguridadCuentaService>();
        services.AddScoped<IAvisosSeguridad, AvisosSeguridad>();
        services.AddScoped<IEmpresasService, EmpresasService>();
        services.AddScoped<ILogoEmpresaService, LogoEmpresaService>();
        services.AddScoped<ICredencialesEmpresaService, CredencialesEmpresaService>();
        services.AddScoped<IInvitacionesUsuario, InvitacionesUsuario>();
        services.AddScoped<ISeguridadService, SeguridadService>();
        services.AddScoped<ISoporteCuentasService, SoporteCuentasService>();
        services.AddScoped<IPermisosPlataformaService, PermisosPlataformaService>();
        services.AddScoped<IClientesService, ClientesService>();
        services.AddScoped<IProductosService, ProductosService>();
        services.AddScoped<IApiKeysService, ApiKeysService>();
        services.AddScoped<ISuscripcionesService, SuscripcionesService>();
        services.AddScoped<IPlanesComercialesService, PlanesComercialesService>();
        services.AddScoped<ISolicitudesPlanPersonalizadoService, SolicitudesPlanPersonalizadoService>();
        services.AddScoped<IPropuestasPersonalizadasService, PropuestasPersonalizadasService>();
        services.AddScoped<ICotizacionPropuestaInmediataService, CotizacionPropuestaInmediataService>();
        services.AddScoped<ISolicitudesPlanPersonalizadoPlataformaService, SolicitudesPlanPersonalizadoPlataformaService>();
        services.AddScoped<ICuponesService, CuponesService>();
        services.AddScoped<ICotizacionPlanesService, CotizacionPlanesService>();
        services.AddScoped<ICotizacionCuponService, CotizacionCuponService>();
        services.AddScoped<ICotizacionCambioService, CotizacionCambioService>();
        services.AddScoped<IConciliacionAdministrativaService, ConciliacionAdministrativaService>();
        services.AddScoped<ICotizacionRenovacionPromocionalService, CotizacionRenovacionPromocionalService>();
        services.AddScoped<IOrdenesContratacionService, OrdenesContratacionService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IProcesadorEventosPago, ProcesadorEventosPago>();
        services.AddScoped<ICargosTokenizadosService, CargosTokenizadosService>();
        services.AddScoped<ITarjetasPagoService, TarjetasPagoService>();
        services.AddScoped<IConciliacionTarjetasService, ConciliacionTarjetasService>();
        services.AddScoped<IRenovacionAutorizacionService, RenovacionAutorizacionService>();
        services.AddScoped<IRenovacionProyeccionService, RenovacionProyeccionService>();
        services.AddScoped<IEnvioRenovacionService, EnvioRenovacionService>();
        services.AddScoped<IProcesadorRenovacionesService, ProcesadorRenovacionesService>();
        services.AddScoped<IVouchersTransferenciaService, VouchersTransferenciaService>();
        services.AddScoped<IInformacionTransferenciaService, InformacionTransferenciaService>();
        services.AddScoped<IDisponibilidadPagosService, DisponibilidadPagosService>();
        services.AddScoped<ISesionIzipayService, SesionIzipayService>();
        services.AddScoped<IProcesadorNotificacionesIzipay, ProcesadorNotificacionesIzipay>();
        services.AddScoped<IDestinosTransferenciaService, DestinosTransferenciaService>();
        services.AddScoped<IRevisionVouchersService, RevisionVouchersService>();
        services.AddScoped<IEntidadesFinancierasService, EntidadesFinancierasService>();
        services.AddScoped<IPanelPlataformaService, PanelPlataformaService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IComprobantesService, ComprobantesService>();
        services.AddScoped<IAtajosEmisionService, AtajosEmisionService>();
        services.AddScoped<IGuiasRemisionService, GuiasRemisionService>();
        services.AddScoped<IWebhooksService, WebhooksService>();
        services.AddScoped<IProcesadorWebhooks, ProcesadorWebhooks>();
        services.AddScoped<IPublicadorWebhooks, PublicadorWebhooks>();
        services.AddScoped<IDescargasMasivasService, DescargasMasivasService>();
        services.AddScoped<ICorreoComprobantesService, CorreoComprobantesService>();
        services.AddScoped<ICompartirComprobantesService, CompartirComprobantesService>();
        services.AddScoped<IPanelService, PanelService>();
        services.AddScoped<IAlertasCorreoService, AlertasCorreoService>();
        services.AddScoped<IAvisosRenovacionService, AvisosRenovacionService>();
        services.AddScoped<IReservasCuponService, ReservasCuponService>();
        services.AddScoped<IEnvioComprobantes, EnvioComprobantes>();
        services.AddScoped<ILotesSunatService, LotesSunatService>();
        services.AddScoped<IProcesadorLotesSunat, ProcesadorLotesSunat>();

        return services;
    }
}