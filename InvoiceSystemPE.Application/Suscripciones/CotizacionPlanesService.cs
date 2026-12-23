using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Obtiene una vista preliminar del precio sin comprometer una transacción comercial.</summary>
public sealed class CotizacionPlanesService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, TimeProvider reloj) : ICotizacionPlanesService
{
    /// <inheritdoc />
    public async Task<ApiResponse<CotizacionPlan>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionPlan solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || string.IsNullOrWhiteSpace(solicitud.CodigoPlan))
        {
            return ApiResponse<CotizacionPlan>.Invalid("codigoPlan", AppResponseMessages.BusinessErrors.Validation086, AppResponseCodes.Messages.BusinessErrors.Validation086);
        }

        if (!Enum.IsDefined(solicitud.Ciclo))
        {
            return ApiResponse<CotizacionPlan>.Invalid("ciclo", AppResponseMessages.BusinessErrors.Validation087, AppResponseCodes.Messages.BusinessErrors.Validation087);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<CotizacionPlan>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden023, AppResponseCodes.Messages.BusinessErrors.Forbidden023);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<CotizacionPlan>.NotFound(AppResponseMessages.BusinessErrors.NotFound029, AppResponseCodes.Messages.BusinessErrors.NotFound029);
        }

        var actual = await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
        if (actual is null || actual.Estado != EstadoSuscripcion.Prueba)
        {
            return ApiResponse<CotizacionPlan>.Conflict(AppResponseMessages.BusinessErrors.Conflict093, AppResponseCodes.Messages.BusinessErrors.Conflict093);
        }

        var codigo = solicitud.CodigoPlan.Trim();
        var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
        var plan = planes.FirstOrDefault(p => string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
        if (plan is null)
        {
            return ApiResponse<CotizacionPlan>.NotFound(AppResponseMessages.BusinessErrors.NotFound027, AppResponseCodes.Messages.BusinessErrors.NotFound027);
        }

        var importe = solicitud.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual;
        if (importe <= 0)
        {
            return ApiResponse<CotizacionPlan>.Invalid("codigoPlan", AppResponseMessages.BusinessErrors.Validation084, AppResponseCodes.Messages.BusinessErrors.Validation084);
        }

        return ApiResponse<CotizacionPlan>.Ok(new CotizacionPlan(plan.Codigo, plan.Nombre, solicitud.Ciclo, importe, reloj.GetUtcNow().UtcDateTime, true), AppResponseMessages.EndpointOperations.SuscripcionCotizar, AppResponseCodes.Messages.EndpointOperations.SuscripcionCotizar);
    }
}