using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InvoiceSystemPE.IntegrationTests.Seed;

/// <summary>
/// Base en memoria para las pruebas de la API, con los datos de referencia que la API necesita para registrar cuentas
/// (permisos, perfiles predefinidos, idiomas y textos), tomados de los scripts de semilla.
/// </summary>
internal static class TestDatabase
{
    /// <summary>
    /// Registra el contexto con una base en memoria y la carga al arrancar la aplicación de prueba.
    /// </summary>
    /// <param name="services">Servicios de la aplicación de prueba.</param>
    /// <param name="name">Nombre de la base en memoria.</param>
    /// <returns>Los mismos servicios.</returns>
    public static IServiceCollection AddSeededInMemoryDatabase(this IServiceCollection services, string name)
    {
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(name));
        services.AddHostedService<SeedOnStart>();

        return services;
    }

    /// <summary>
    /// Carga los datos de referencia al arrancar (una sola vez por base).
    /// </summary>
    private sealed class SeedOnStart(IServiceScopeFactory scopes) : IHostedService
    {
        /// <summary>
        /// Carga los permisos, perfiles predefinidos y textos.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>Una tarea que termina al cargar.</returns>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = scopes.CreateScope();
            await SeedLoader.LoadSecurityAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        /// <summary>
        /// No hace nada al detener.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>Una tarea completada.</returns>
        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}