using Microsoft.Extensions.DependencyInjection;

using InvoiceSystemPE.Documents.Comprobantes;
using InvoiceSystemPE.Domain.Interfaces;

using QuestPDF.Infrastructure;

namespace InvoiceSystemPE.Documents.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>Registra los servicios de la capa Documents (PDF y QR).</summary>
    public static IServiceCollection AddDocumentServices(this IServiceCollection services)
    {
        // Licencia Community: gratuita para empresas con ingresos anuales menores a USD 1M.
        // Antes de producción se confirma la licencia vigente en docs/PENDIENTES.md (G5).
        QuestPDF.Settings.License = LicenseType.Community;
        services.AddSingleton<IGeneradorPdfComprobante, GeneradorPdfComprobante>();
        return services;
    }
}