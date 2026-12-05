using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Publica y acepta propuestas sin modificar suscripciones ni generar cobros.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class PropuestasPersonalizadasService(IRepositorioSolicitudesPlanPersonalizado solicitudes, IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioUsuarios usuarios, IRepositorioSuscripciones planes, IRepositorioAplicacionPagos pagos, OpcionesCheckout opciones, TimeProvider reloj)
{
    /// <summary>Publica una propuesta inmutable para la solicitud indicada.</summary>
    public async Task<Resultado<PropuestaPersonalizadaDetalle>> ProponerAsync(Guid operadorId, Guid solicitudId, PropuestaPersonalizadaEntrada entrada, CancellationToken cancellationToken = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (solicitudId == Guid.Empty || entrada is null || string.IsNullOrWhiteSpace(entrada.CodigoPlanBase) || entrada.CodigoPlanBase.Length > 20 || entrada.Precio < 0 || entrada.Precio > 9999999999999999.99m || decimal.Round(entrada.Precio, 2) != entrada.Precio || entrada.PrecioRenovacion is <= 0 or > 9999999999999999.99m || entrada.PrecioRenovacion is { } precioRenovacion && decimal.Round(precioRenovacion, 2) != precioRenovacion || entrada.Moneda != "PEN" || !Enum.IsDefined(entrada.Ciclo) || entrada.MaxEmpresas is <= 0 || entrada.MaxUsuarios is <= 0 || entrada.MaxComprobantes is <= 0 || string.IsNullOrWhiteSpace(entrada.Condiciones) || entrada.Condiciones.Length > 2000 || entrada.Condiciones.Any(char.IsControl) || entrada.VenceEl.Kind != DateTimeKind.Utc || entrada.VenceEl <= ahora)
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Invalido("propuesta", "Revisa precio, moneda, ciclo, límites, condiciones y vencimiento UTC.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Prohibido("El operador no está disponible.");
        }

        var plan = (await planes.ListarPlanesAsync(cancellationToken)).FirstOrDefault(x => string.Equals(x.Codigo, entrada.CodigoPlanBase.Trim(), StringComparison.OrdinalIgnoreCase));
        if (plan is null || (entrada.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) <= 0)
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Conflicto("El plan base de pago no está disponible.");
        }

        var propuesta = new PropuestaPlanPersonalizado { PlanBaseId = plan.Id, CodigoPlanBase = plan.Codigo, NombrePlanBase = plan.Nombre, Precio = entrada.Precio, PrecioRenovacion = entrada.PrecioRenovacion, Moneda = entrada.Moneda, Ciclo = entrada.Ciclo, MaxEmpresas = entrada.MaxEmpresas, MaxUsuarios = entrada.MaxUsuarios, MaxComprobantes = entrada.MaxComprobantes, PermiteApi = entrada.PermiteApi, Condiciones = entrada.Condiciones.Trim(), VenceEl = entrada.VenceEl, CreadoEl = ahora, CreadoPor = operadorId };
        var guardada = await solicitudes.ProponerAsync(solicitudId, propuesta, cancellationToken);
        return guardada is null ? Resultado<PropuestaPersonalizadaDetalle>.Conflicto("La solicitud no existe, la cuenta está inactiva o ya tiene una propuesta aceptada.") : Resultado<PropuestaPersonalizadaDetalle>.Ok(Mapear(guardada));
    }

    /// <summary>Consulta la propuesta de una solicitud perteneciente a la cuenta.</summary>
    public async Task<Resultado<PropuestaPersonalizadaDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Prohibido("Solo el propietario puede consultar propuestas de la cuenta.");
        }

        var propuesta = await solicitudes.ObtenerPropuestaAsync(cuenta.Value, solicitudId, cancellationToken);
        return propuesta is null ? Resultado<PropuestaPersonalizadaDetalle>.NoEncontrado("No encontramos una propuesta para esta solicitud.") : Resultado<PropuestaPersonalizadaDetalle>.Ok(Mapear(propuesta));
    }

    /// <summary>Lista versiones anteriores y vigentes de una solicitud de la cuenta.</summary>
    public async Task<Resultado<IReadOnlyList<PropuestaPersonalizadaDetalle>>> HistorialAsync(int empresaId, Guid usuarioId, Guid solicitudId, int antesVersion, int limite, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty || antesVersion < 0 || limite is < 1 or > 100)
        {
            return Resultado<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Invalido("paginacion", "Revisa la solicitud, el cursor y el límite.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Prohibido("Solo el propietario puede consultar propuestas de la cuenta.");
        }

        var lista = await solicitudes.HistorialPropuestasAsync(cuenta.Value, solicitudId, antesVersion, limite, cancellationToken);
        return Resultado<IReadOnlyList<PropuestaPersonalizadaDetalle>>.Ok([.. lista.Select(Mapear)]);
    }

    /// <summary>Acepta una propuesta vigente sin contratar ni iniciar un pago.</summary>
    public async Task<Resultado<PropuestaPersonalizadaDetalle>> AceptarAsync(int empresaId, Guid usuarioId, Guid propuestaId, bool acepta, CancellationToken cancellationToken = default)
    {
        if (!acepta || propuestaId == Guid.Empty)
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Invalido("acepta", "Confirma que aceptas la propuesta presentada.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<PropuestaPersonalizadaDetalle>.Prohibido("Solo el propietario puede aceptar propuestas de la cuenta.");
        }

        var propuesta = await solicitudes.AceptarPropuestaAsync(cuenta.Value, propuestaId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return propuesta is null ? Resultado<PropuestaPersonalizadaDetalle>.Conflicto("La propuesta no existe, venció o no pertenece a esta cuenta.") : Resultado<PropuestaPersonalizadaDetalle>.Ok(Mapear(propuesta));
    }

    /// <summary>Crea una orden desde una propuesta aceptada, sin activar la suscripción.</summary>
    public async Task<Resultado<OrdenContratacionDetalle>> CrearOrdenAsync(int empresaId, Guid usuarioId, Guid propuestaId, Guid clave, CancellationToken cancellationToken = default)
    {
        if (propuestaId == Guid.Empty || clave == Guid.Empty)
        {
            return Resultado<OrdenContratacionDetalle>.Invalido("claveIdempotencia", "Indica la propuesta y una clave de operación válidas.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario puede contratar propuestas de la cuenta.");
        }

        var orden = await solicitudes.CrearOrdenAsync(cuenta.Value, propuestaId, usuarioId, clave, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        if (orden is null)
        {
            return Resultado<OrdenContratacionDetalle>.Conflicto("La propuesta venció, no está aceptada o la cuenta no admite esta contratación.");
        }

        return Resultado<OrdenContratacionDetalle>.Ok(new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<InvoiceSystemPE.Common.Enums.CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional));
    }

    /// <summary>Crea una orden inmediata tras confirmar y recalcular la cotización.</summary>
    public async Task<Resultado<OrdenContratacionDetalle>> CrearOrdenInmediataAsync(int empresaId, Guid usuarioId, OrdenInmediataPersonalizadaEntrada entrada, CancellationToken cancellationToken = default)
    {
        var cotizacion = entrada?.Cotizacion;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (entrada is not { Acepta: true } || entrada.ClaveIdempotencia == Guid.Empty || cotizacion is null || cotizacion.PropuestaId == Guid.Empty || cotizacion.ConsultadoEl.Kind != DateTimeKind.Utc
            || cotizacion.ConsultadoEl > ahora || cotizacion.FinPeriodo <= ahora || opciones.MinutosVigencia is <= 0 or > 525600 || cotizacion.ConsultadoEl > DateTime.MaxValue.AddMinutes(-opciones.MinutosVigencia))
        {
            return Resultado<OrdenContratacionDetalle>.Invalido("cotizacion", "Confirma una cotización inmediata válida.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario puede contratar propuestas de la cuenta.");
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
            return Resultado<OrdenContratacionDetalle>.Conflicto("La cotización venció, cambió o requiere revisión. Solicita una nueva.");
        }

        return Resultado<OrdenContratacionDetalle>.Ok(new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<InvoiceSystemPE.Common.Enums.CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional));
    }

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    public async Task<Resultado<bool>> AplicarGratuitaAsync(int empresaId, Guid usuarioId, Guid ordenId, bool acepta, CancellationToken cancellationToken = default)
    {
        if (!acepta || ordenId == Guid.Empty)
        {
            return Resultado<bool>.Invalido("acepta", "Confirma que deseas aplicar la propuesta gratuita.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede aplicar propuestas de la cuenta.");
        }

        var periodo = await pagos.AplicarPropuestaGratuitaAsync(cuenta.Value, ordenId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? Resultado<bool>.Conflicto("La propuesta no está disponible para aplicarse o requiere revisión.") : Resultado<bool>.Ok(true);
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