using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula un descuento proporcional referencial para el primer período de contratación.</summary>
public sealed class CotizacionCuponService(ICotizacionPlanesService cotizaciones, IRepositorioSeguridad seguridad, IRepositorioCupones cupones, TimeProvider reloj) : ICotizacionCuponService
{
    /// <inheritdoc />
    public async Task<Resultado<CotizacionCupon>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionCupon solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.CodigoCupon?.Trim().ToUpperInvariant();
        if (solicitud is null || string.IsNullOrWhiteSpace(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            return Resultado<CotizacionCupon>.Invalido("cupon", "Indica un código de cupón válido.");
        }

        var basePlan = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(solicitud.CodigoPlan, solicitud.Ciclo), cancellationToken);
        if (!basePlan.Exito)
        {
            return basePlan.Error switch
            {
                TipoError.Prohibido => Resultado<CotizacionCupon>.Prohibido(basePlan.Mensaje),
                TipoError.NoEncontrado => Resultado<CotizacionCupon>.NoEncontrado(basePlan.Mensaje),
                TipoError.Invalido => Resultado<CotizacionCupon>.Invalido(basePlan.Errores),
                _ => Resultado<CotizacionCupon>.Conflicto(basePlan.Mensaje ?? "No se puede consultar ese plan.")
            };
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var cupon = cuentaId is null ? null : await cupones.ObtenerDisponibleAsync(codigo, cuentaId.Value, basePlan.Valor.CodigoPlan, ahora, cancellationToken);
        if (cupon is null)
        {
            return Resultado<CotizacionCupon>.NoEncontrado("El cupón no está disponible para esta contratación.");
        }

        var (descuento, fin, finCobertura) = CalculoDescuentoCupon.Calcular(cupon, solicitud.Ciclo, basePlan.Valor.ImporteReferencial, ahora);

        return Resultado<CotizacionCupon>.Ok(new CotizacionCupon(basePlan.Valor.CodigoPlan, basePlan.Valor.NombrePlan, solicitud.Ciclo, cupon.Codigo, cupon.Porcentaje, basePlan.Valor.ImporteReferencial, descuento, basePlan.Valor.ImporteReferencial - descuento, ahora, fin, finCobertura, true));
    }
}