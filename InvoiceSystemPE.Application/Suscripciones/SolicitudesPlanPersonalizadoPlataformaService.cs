using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta administrativa auditada de solicitudes comerciales.</summary>
public sealed class SolicitudesPlanPersonalizadoPlataformaService(IRepositorioSolicitudesPlanPersonalizado solicitudes, IRepositorioUsuarios usuarios, IRegistroAuditoria auditoria, TimeProvider reloj)
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas y conserva el motivo para el titular.</summary>
    public async Task<Resultado<bool>> CerrarAsync(Guid operadorId, Guid solicitudId, string motivo, CancellationToken cancellationToken = default)
    {
        motivo = motivo?.Trim();
        if (solicitudId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return Resultado<bool>.Invalido("motivo", "Indica el motivo del cierre, con un máximo de 500 caracteres.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        return await solicitudes.CerrarAsync(solicitudId, operadorId, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken)
            ? Resultado<bool>.Ok(true)
            : Resultado<bool>.Conflicto("La solicitud ya no se puede cerrar o tiene una propuesta aceptada.");
    }

    /// <summary>Lista solicitudes para un operador activo con MFA.</summary>
    public async Task<Resultado<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>> ListarAsync(Guid operadorId, long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        if (antesDe < 0 || limite is < 1 or > 100)
        {
            return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Invalido("paginacion", "Revisa el cursor y el límite de resultados.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Prohibido("El operador no está disponible.");
        }

        var lista = await solicitudes.ListarPlataformaAsync(antesDe, limite, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.planes-personalizados.listar", Entidad = nameof(SolicitudPlanPersonalizado), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Ok([.. lista.Select(x =>
        {
            var vigente = x.Propuestas.SingleOrDefault();
            var estado = (x.RetiradaEl, x.CerradaEl, vigente) switch
            {
                (not null, _, _) => "retirada",
                (_, not null, _) => "cerrada",
                (_, _, null) => "pendiente",
                (_, _, { AceptadoEl: not null }) => "aceptada",
                (_, _, var propuesta) when propuesta.VenceEl <= ahora => "vencida",
                _ => "propuesta"
            };
            return new SolicitudPlanPersonalizadoPlataforma(x.Cuenta.IdPublico, x.Cuenta.Nombre, new SolicitudPlanPersonalizadoDetalle(x.IdPublico, x.Id, x.Empresas, x.Usuarios, x.ComprobantesMensuales, x.RequiereApi, x.Detalle, x.SolicitadoEl, x.RetiradaEl, x.CerradaEl, x.MotivoCierre), vigente is null ? null : PropuestasPersonalizadasService.Mapear(vigente), estado);
        })]);
    }
}