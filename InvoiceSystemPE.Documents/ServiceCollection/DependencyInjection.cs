using Microsoft.Extensions.DependencyInjection;

namespace InvoiceSystemPE.Documents.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Documents (PDF y QR).</summary>
    public static IServiceCollection AddDocumentServices(this IServiceCollection services)
    {
        // Los servicios se irán registrando aquí conforme se implementen.
        return services;
    }
}
