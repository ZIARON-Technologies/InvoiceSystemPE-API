using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta administrativa auditada de solicitudes comerciales.</summary>
public sealed class SolicitudesPlanPersonalizadoPlataformaService(IRepositorioSolicitudesPlanPersonalizado solicitudes, IRepositorioUsuarios usuarios, IRegistroAuditoria auditoria, TimeProvider reloj) : ISolicitudesPlanPersonalizadoPlataformaService
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas y conserva el motivo para el titular.</summary>
    public async Task<ApiResponse<bool>> CerrarAsync(Guid operadorId, Guid solicitudId, string motivo, CancellationToken cancellationToken = default)
    {
        motivo = motivo?.Trim();
        if (solicitudId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<bool>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation123, AppResponseCodes.Messages.BusinessErrors.Validation123);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        return await solicitudes.CerrarAsync(solicitudId, operadorId, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken)
            ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoCerrar, AppResponseCodes.Messages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoCerrar)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict159, AppResponseCodes.Messages.BusinessErrors.Conflict159);
    }

    /// <summary>Lista solicitudes para un operador activo con MFA.</summary>
    public async Task<ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>> ListarAsync(Guid operadorId, long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        if (antesDe < 0 || limite is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation124, AppResponseCodes.Messages.BusinessErrors.Validation124);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var lista = await solicitudes.ListarPlataformaAsync(antesDe, limite, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.planes-personalizados.listar", Entidad = nameof(SolicitudPlanPersonalizado), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoPlataforma>>.Ok([.. lista.Select(x =>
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
        })], AppResponseMessages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoListar, AppResponseCodes.Messages.EndpointOperations.PlataformaSolicitudesPlanPersonalizadoListar);
    }
}