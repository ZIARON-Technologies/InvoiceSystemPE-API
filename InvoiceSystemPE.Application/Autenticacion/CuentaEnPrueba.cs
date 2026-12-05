using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Crea la cuenta con el plan y la duración de prueba configurados.</summary>
public static class CuentaEnPrueba
{
    /// <summary>Prepara una cuenta sin persistirla ni habilitar acceso a la API pública.</summary>
    /// <param name="usuario">Titular de la cuenta.</param>
    /// <param name="opciones">Plan y duración configurados para la prueba.</param>
    /// <param name="planes">Catálogo de planes activos.</param>
    /// <param name="reloj">Fuente de tiempo UTC.</param>
    /// <param name="cancellationToken">Cancela la consulta del plan.</param>
    /// <returns>Cuenta preparada con su suscripción de prueba.</returns>
    public static async Task<Cuenta> CrearAsync(Usuario usuario, OpcionesPrueba opciones, IRepositorioSuscripciones planes, TimeProvider reloj, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(opciones.CodigoPlan) || opciones.DuracionDias is < 1 or > 3650)
        {
            throw new InvalidOperationException("Configura un código de plan y una duración válidos para el período de prueba.");
        }

        var plan = (await planes.ListarPlanesAsync(cancellationToken)).SingleOrDefault(p => p.Codigo == opciones.CodigoPlan);
        if (plan is null || plan.PrecioMensual != 0 || plan.PrecioAnual != 0 || plan.MaxComprobantesMes is not > 0)
        {
            throw new InvalidOperationException("El plan de prueba configurado debe estar activo, ser gratuito y tener un límite de comprobantes.");
        }

        var inicio = reloj.GetUtcNow().UtcDateTime;
        return new Cuenta { Nombre = usuario.NombreCompleto, CorreoContacto = usuario.Correo, Perfiles = PerfilesPredefinidos.Crear(), Suscripciones = [new Suscripcion { PlanId = plan.Id, Estado = EstadoSuscripcion.Prueba, FechaInicio = inicio, FinPrueba = inicio.AddDays(opciones.DuracionDias), LimitePruebaComprobantes = plan.MaxComprobantesMes }] };
    }
}