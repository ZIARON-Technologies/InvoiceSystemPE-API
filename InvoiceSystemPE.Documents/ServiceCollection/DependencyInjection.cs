using InvoiceSystemPE.Documents.Comprobantes;
using InvoiceSystemPE.Documents.GuiasRemision;
using InvoiceSystemPE.Documents.Qr;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.DependencyInjection;

using QuestPDF.Infrastructure;

namespace InvoiceSystemPE.Documents.ServiceCollection;

public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa Documents (PDF y QR).
    /// </summary>
    /// <param name="services">Valor de entrada 'services'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IServiceCollection AddDocumentServices(this IServiceCollection services)
    {
        // Licencia Community: gratuita para empresas con ingresos anuales menores a USD 1M.
        // Antes de producción se confirma la licencia vigente (Community: ingresos brutos menores a USD 1 000 000; docs/PENDIENTES.md, sección 6).
        QuestPDF.Settings.License = LicenseType.Community;
        services.AddSingleton<IGeneradorPdfComprobante, GeneradorPdfComprobante>();
        services.AddSingleton<IGeneradorPdfGuiaRemision, GeneradorPdfGuiaRemision>();
        services.AddSingleton<IGeneradorQr, GeneradorQr>();

        return services;
    }
}