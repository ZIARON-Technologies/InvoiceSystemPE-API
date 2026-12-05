using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Obtiene una vista preliminar del precio sin comprometer una transacción comercial.</summary>
public sealed class CotizacionPlanesService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, TimeProvider reloj) : ICotizacionPlanesService
{
    /// <inheritdoc />
    public async Task<Resultado<CotizacionPlan>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionPlan solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || string.IsNullOrWhiteSpace(solicitud.CodigoPlan))
        {
            return Resultado<CotizacionPlan>.Invalido("codigoPlan", "Selecciona un plan disponible.");
        }

        if (!Enum.IsDefined(solicitud.Ciclo))
        {
            return Resultado<CotizacionPlan>.Invalido("ciclo", "Selecciona un ciclo mensual o anual.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<CotizacionPlan>.Prohibido("Solo el propietario de la cuenta puede consultar la contratación de un plan.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<CotizacionPlan>.NoEncontrado("No encontramos la cuenta de la empresa activa.");
        }

        var actual = await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
        if (actual is null || actual.Estado != EstadoSuscripcion.Prueba)
        {
            return Resultado<CotizacionPlan>.Conflicto("La cotización de cambios para planes contratados aún no está disponible.");
        }

        var codigo = solicitud.CodigoPlan.Trim();
        var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
        var plan = planes.FirstOrDefault(p => string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
        if (plan is null)
        {
            return Resultado<CotizacionPlan>.NoEncontrado("El plan seleccionado no está disponible.");
        }

        var importe = solicitud.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual;
        if (importe <= 0)
        {
            return Resultado<CotizacionPlan>.Invalido("codigoPlan", "Selecciona un plan de pago con precio disponible.");
        }

        return Resultado<CotizacionPlan>.Ok(new CotizacionPlan(plan.Codigo, plan.Nombre, solicitud.Ciclo, importe, reloj.GetUtcNow().UtcDateTime, true));
    }
}