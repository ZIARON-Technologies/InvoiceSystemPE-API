using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.MiPerfil;
using InvoiceSystemPE.Application.Seguridad;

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
        services.AddScoped<IAutenticacionService, AutenticacionService>();
        services.AddScoped<IMiPerfilService, MiPerfilService>();
        services.AddScoped<IEmpresasService, EmpresasService>();
        services.AddScoped<ISeguridadService, SeguridadService>();
        services.AddScoped<IClientesService, ClientesService>();
        return services;
    }
}