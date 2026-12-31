using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Reserva, envía y consulta cargos tokenizados en el entorno de prueba.</summary>
public interface ITokenizedChargesService
{
    /// <summary>Reserva el intento antes de enviar el token temporal, sin reenvíos automáticos.</summary>
    Task<ApiResponse<TokenizedChargeDetail>> CreateAsync(int companyId, Guid userPublicId, Guid orderId, TokenizedChargeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Continúa, una sola vez, un cargo cuyo primer intento quedó en <c>RequiresAuthentication</c>, con los mismos token y
    /// dispositivo y el resultado de la autenticación 3DS. Deshabilitado mientras el contrato no esté configurado.
    /// </summary>
    Task<ApiResponse<TokenizedChargeDetail>> ContinueAuthenticationAsync(int companyId, Guid userPublicId, Guid orderId, ChargeAuthenticationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Consulta el estado de un cobro con tarjeta de una orden de la cuenta.</summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Identificador público del usuario.</param>
    /// <param name="orderId">Identificador público de la orden.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado del cobro.</returns>
    Task<ApiResponse<TokenizedChargeDetail>> QueryAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Reconcilia internamente un cargo consultado al proveedor tras recibir un evento.</summary>
    Task<ApiResponse<bool>> ProcessQueriedChargeAsync(GatewayCharge charge, CancellationToken cancellationToken = default);

    /// <summary>Registra una devolución, disputa o reversión verificada directamente con la pasarela.</summary>
    Task<ApiResponse<bool>> ProcessIncidentAsync(GatewayCharge charge, CancellationToken cancellationToken = default);
}