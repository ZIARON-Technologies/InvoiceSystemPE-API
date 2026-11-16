using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Series;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvoiceSystemPE.Application.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Application (casos de uso).</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new OpcionesSesion());
        services.TryAddSingleton(new OpcionesEmision());
        services.AddScoped<IAutenticacionService, AutenticacionService>();
        services.AddScoped<IMiPerfilService, MiPerfilService>();
        services.AddScoped<IEmpresasService, EmpresasService>();
        services.AddScoped<ISeguridadService, SeguridadService>();
        services.AddScoped<IClientesService, ClientesService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IComprobantesService, ComprobantesService>();
        services.AddScoped<IEnvioComprobantes, EnvioComprobantes>();
        services.AddScoped<ILotesSunatService, LotesSunatService>();
        services.AddScoped<IProcesadorLotesSunat, ProcesadorLotesSunat>();
        return services;
    }
}