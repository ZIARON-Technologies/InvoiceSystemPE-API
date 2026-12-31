using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Adaptador de cargos de prueba para tarjetas guardadas.</summary>
public interface IRecurringChargeGateway
{
    /// <summary>Indica si el adaptador de prueba está expresamente habilitado.</summary>
    bool Available();

    /// <summary>Crea un cargo de prueba; el llamador debe reservarlo y conciliar respuestas ambiguas.</summary>
    Task<GatewayCharge> CreateAsync(GatewayRecurringChargeRequest request, CancellationToken cancellationToken = default);
}