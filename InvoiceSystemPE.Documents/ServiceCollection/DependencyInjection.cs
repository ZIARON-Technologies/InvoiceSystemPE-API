using InvoiceSystemPE.Documents.Documents;
using InvoiceSystemPE.Documents.DespatchAdvices;
using InvoiceSystemPE.Documents.Qr;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.DependencyInjection;

using QuestPDF.Infrastructure;

namespace InvoiceSystemPE.Documents.ServiceCollection;

/// <summary>
/// Registro de los servicios de la capa Documents en el contenedor de dependencias.
/// </summary>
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
        services.AddSingleton<IDocumentPdfGenerator, DocumentPdfGenerator>();
        services.AddSingleton<IDespatchAdvicePdfGenerator, DespatchAdvicePdfGenerator>();
        services.AddSingleton<IQrGenerator, QrGenerator>();

        return services;
    }
}