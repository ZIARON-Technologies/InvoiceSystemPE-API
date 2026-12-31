using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Adaptador de cargos tokenizados, restringido al entorno de prueba.</summary>
public interface IChargeGateway
{
    /// <summary>Indica si los cargos de prueba están expresamente configurados.</summary>
    bool Available();

    /// <summary>Crea un cargo; no debe reenviarse automáticamente si la respuesta es ambigua.</summary>
    Task<GatewayCharge> CreateAsync(GatewayChargeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Consulta al proveedor antes de aplicar un pago.</summary>
    Task<GatewayCharge> QueryAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si la continuación 3DS está habilitada y su contrato (código e indicador del desafío) está configurado.
    /// Por defecto, no.
    /// </summary>
    bool AvailableAuthentication() => false;

    /// <summary>
    /// Reenvía, una sola vez, el cargo con el resultado de la autenticación 3DS y los mismos token y dispositivo. Solo un
    /// cargo completo de la misma orden cuenta como creado; cualquier otra respuesta es incierta y no se repite.
    /// </summary>
    Task<GatewayCharge> ContinueAsync(GatewayChargeRequest request, Culqi3DsAuthenticationData authentication, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message017);
}