using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Publica y acepta propuestas sin modificar suscripciones ni generar cobros.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class PropuestasPersonalizadasService(IRepositorioSolicitudesPlanPersonalizado solicitudes, IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioUsuarios usuarios, IRepositorioSuscripciones planes, IRepositorioAplicacionPagos pagos, OpcionesCheckout opciones, TimeProvider reloj) : IPropuestasPersonalizadasService
{
    /// <summary>Publica una propuesta inmutable para la solicitud indicada.</summary>
    public async Task<ApiResponse<PropuestaPersonalizadaDetalle>> ProponerAsync(Guid operadorId, Guid solicitudId, PropuestaPersonalizadaEntrada entrada, CancellationToken cancellationToken = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (solicitudId == Guid.Empty || entrada is null || string.IsNullOrWhiteSpace(entrada.CodigoPlanBase) || entrada.CodigoPlanBase.Length > 20 || entrada.Precio < 0 || entrada.Precio > 9999999999999999.99m || decimal.Round(entrada.Precio, 2) != entrada.Precio || entrada.PrecioRenovacion is <= 0 or > 9999999999999999.99m || entrada.PrecioRenovacion is { } precioRenovacion && decimal.Round(precioRenovacion, 2) != precioRenovacion || entrada.Moneda != "PEN" || !Enum.IsDefined(entrada.Ciclo) || entrada.MaxEmpresas is <= 0 || entrada.MaxUsuarios is <= 0 || entrada.MaxComprobantes is <= 0 || string.IsNullOrWhiteSpace(entrada.Condiciones) || entrada.Condiciones.Length > 2000 || entrada.Condiciones.Any(char.IsControl) || entrada.VenceEl.Kind != DateTimeKind.Utc || entrada.VenceEl <= ahora)
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Invalid("propuesta", AppResponseMessages.BusinessErrors.Validation112, AppResponseCodes.Messages.BusinessErrors.Validation112);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var plan = (await planes.ListarPlanesAsync(cancellationToken)).FirstOrDefault(x => string.Equals(x.Codigo, entrada.CodigoPlanBase.Trim(), StringComparison.OrdinalIgnoreCase));
        if (plan is null || (entrada.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) <= 0)
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict136, AppResponseCodes.Messages.BusinessErrors.Conflict136);
        }

        var propuesta = new PropuestaPlanPersonalizado { PlanBaseId = plan.Id, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = entrada.Precio, PrecioRenovacion = entrada.PrecioRenovacion, Moneda = entrada.Moneda, Ciclo = entrada.Ciclo, MaxEmpresas = entrada.MaxEmpresas, MaxUsuarios = entrada.MaxUsuarios, MaxComprobantes = entrada.MaxComprobantes, PermiteApi = entrada.PermiteApi, Condiciones = entrada.Condiciones.Trim(), VenceEl = entrada.VenceEl, CreadoEl = ahora, CreadoPor = operadorId };
        var guardada = await solicitudes.ProponerAsync(solicitudId, propuesta, cancellationToken);
        return guardada is null ? ApiResponse<PropuestaPersonalizadaDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict137, AppResponseCodes.Messages.BusinessErrors.Conflict137) : ApiResponse<PropuestaPersonalizadaDetalle>.Ok(Mapear(guardada), AppResponseMessages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoProponer, AppResponseCodes.Messages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoProponer);
    }

    /// <summary>Consulta la propuesta de una solicitud perteneciente a la cuenta.</summary>
    public async Task<ApiResponse<PropuestaPersonalizadaDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden039, AppResponseCodes.Messages.BusinessErrors.Forbidden039);
        }

        var propuesta = await solicitudes.ObtenerPropuestaAsync(cuenta.Value, solicitudId, cancellationToken);
        return propuesta is null ? ApiResponse<PropuestaPersonalizadaDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound034, AppResponseCodes.Messages.BusinessErrors.NotFound034) : ApiResponse<PropuestaPersonalizadaDetalle>.Ok(Mapear(propuesta), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoObtenerPropuesta, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoObtenerPropuesta);
    }

    /// <summary>Lista versiones anteriores y vigentes de una solicitud de la cuenta.</summary>
    public async Task<ApiResponse<IReadOnlyList<PropuestaPersonalizadaDetalle>>> HistorialAsync(int empresaId, Guid usuarioId, Guid solicitudId, int antesVersion, int limite, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty || antesVersion < 0 || limite is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation113, AppResponseCodes.Messages.BusinessErrors.Validation113);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden039, AppResponseCodes.Messages.BusinessErrors.Forbidden039);
        }

        var lista = await solicitudes.HistorialPropuestasAsync(cuenta.Value, solicitudId, antesVersion, limite, cancellationToken);
        return ApiResponse<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Ok([.. lista.Select(Mapear)], AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoHistorial, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoHistorial);
    }

    /// <summary>Acepta una propuesta vigente sin contratar ni iniciar un pago.</summary>
    public async Task<ApiResponse<PropuestaPersonalizadaDetalle>> AceptarAsync(int empresaId, Guid usuarioId, Guid propuestaId, bool acepta, CancellationToken cancellationToken = default)
    {
        if (!acepta || propuestaId == Guid.Empty)
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Invalid("acepta", AppResponseMessages.BusinessErrors.Validation114, AppResponseCodes.Messages.BusinessErrors.Validation114);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<PropuestaPersonalizadaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden040, AppResponseCodes.Messages.BusinessErrors.Forbidden040);
        }

        var propuesta = await solicitudes.AceptarPropuestaAsync(cuenta.Value, propuestaId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return propuesta is null ? ApiResponse<PropuestaPersonalizadaDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict138, AppResponseCodes.Messages.BusinessErrors.Conflict138) : ApiResponse<PropuestaPersonalizadaDetalle>.Ok(Mapear(propuesta), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoAceptar, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoAceptar);
    }

    /// <summary>Crea una orden desde una propuesta aceptada, sin activar la suscripción.</summary>
    public async Task<ApiResponse<OrdenContratacionDetalle>> CrearOrdenAsync(int empresaId, Guid usuarioId, Guid propuestaId, Guid clave, CancellationToken cancellationToken = default)
    {
        if (propuestaId == Guid.Empty || clave == Guid.Empty)
        {
            return ApiResponse<OrdenContratacionDetalle>.Invalid("claveIdempotencia", AppResponseMessages.BusinessErrors.Validation115, AppResponseCodes.Messages.BusinessErrors.Validation115);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden041, AppResponseCodes.Messages.BusinessErrors.Forbidden041);
        }

        var orden = await solicitudes.CrearOrdenAsync(cuenta.Value, propuestaId, usuarioId, clave, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        if (orden is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict139, AppResponseCodes.Messages.BusinessErrors.Conflict139);
        }

        return ApiResponse<OrdenContratacionDetalle>.Ok(new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<InvoiceSystemPE.Common.Enums.CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, true), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoCrearOrden, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoCrearOrden);
    }

    /// <summary>Crea una orden inmediata tras confirmar y recalcular la cotización.</summary>
    public async Task<ApiResponse<OrdenContratacionDetalle>> CrearOrdenInmediataAsync(int empresaId, Guid usuarioId, OrdenInmediataPersonalizadaEntrada entrada, CancellationToken cancellationToken = default)
    {
        var cotizacion = entrada?.Cotizacion;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (entrada is not { Acepta: true } || entrada.ClaveIdempotencia == Guid.Empty || cotizacion is null || cotizacion.PropuestaId == Guid.Empty || cotizacion.ConsultadoEl.Kind != DateTimeKind.Utc
            || cotizacion.ConsultadoEl > ahora || cotizacion.FinPeriodo <= ahora || opciones.MinutosVigencia is <= 0 or > 525600 || cotizacion.ConsultadoEl > DateTime.MaxValue.AddMinutes(-opciones.MinutosVigencia))
        {
            return ApiResponse<OrdenContratacionDetalle>.Invalid("cotizacion", AppResponseMessages.BusinessErrors.Validation116, AppResponseCodes.Messages.BusinessErrors.Validation116);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden041, AppResponseCodes.Messages.BusinessErrors.Forbidden041);
        }

        var vence = cotizacion.ConsultadoEl.AddMinutes(opciones.MinutosVigencia);
        if (cotizacion.FinPeriodo < vence)
        {
            vence = cotizacion.FinPeriodo;
        }

        var datos = new SolicitudOrdenPersonalizadaInmediata(cuenta.Value, cotizacion.PropuestaId, usuarioId, entrada.ClaveIdempotencia, cotizacion.ConsultadoEl, cotizacion.FinPeriodo, cotizacion.PrecioCiclo, cotizacion.CreditoNoConsumido, cotizacion.CostoProporcional, cotizacion.ImporteReferencial, vence);
        var orden = await solicitudes.CrearOrdenInmediataAsync(datos, ahora, cancellationToken);
        if (orden is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict140, AppResponseCodes.Messages.BusinessErrors.Conflict140);
        }

        return ApiResponse<OrdenContratacionDetalle>.Ok(new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<InvoiceSystemPE.Common.Enums.CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, true), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoCrearOrdenInmediata, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoCrearOrdenInmediata);
    }

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    public async Task<ApiResponse<bool>> AplicarGratuitaAsync(int empresaId, Guid usuarioId, Guid ordenId, bool acepta, CancellationToken cancellationToken = default)
    {
        if (!acepta || ordenId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("acepta", AppResponseMessages.BusinessErrors.Validation117, AppResponseCodes.Messages.BusinessErrors.Validation117);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden042, AppResponseCodes.Messages.BusinessErrors.Forbidden042);
        }

        var periodo = await pagos.AplicarPropuestaGratuitaAsync(cuenta.Value, ordenId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict141, AppResponseCodes.Messages.BusinessErrors.Conflict141) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoAplicarGratuita, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoAplicarGratuita);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    internal static PropuestaPersonalizadaDetalle Mapear(PropuestaPlanPersonalizado p)
    {
        return new PropuestaPersonalizadaDetalle(p.IdPublico, p.Version, p.CodigoPlanBase, p.NombrePlanBase, p.Precio, p.Moneda, p.Ciclo, p.MaxEmpresas, p.MaxUsuarios, p.MaxComprobantes, p.PermiteApi, p.Condiciones, p.VenceEl, p.CreadoEl, p.AceptadoEl, p.ReemplazadaEl, p.PrecioRenovacion);
    }
}