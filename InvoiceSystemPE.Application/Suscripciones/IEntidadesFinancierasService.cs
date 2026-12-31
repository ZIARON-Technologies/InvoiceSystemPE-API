using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Catálogo de entidades financieras bajo autorización de plataforma.</summary>
public interface IEntidadesFinancierasService
{
    /// <summary>Lista las entidades registradas.</summary>
    Task<ApiResponse<IReadOnlyList<EntidadFinancieraDetalle>>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Agrega una entidad con código permanente y auditoría.</summary>
    Task<ApiResponse<EntidadFinancieraDetalle>> CrearAsync(Guid operadorId, SolicitudEntidadFinanciera solicitud, CancellationToken cancellationToken = default);

    /// <summary>Actualiza una entidad existente sin modificar su código.</summary>
    Task<ApiResponse<bool>> ActualizarAsync(Guid operadorId, Guid idPublico, ActualizacionEntidadFinanciera solicitud, CancellationToken cancellationToken = default);
}