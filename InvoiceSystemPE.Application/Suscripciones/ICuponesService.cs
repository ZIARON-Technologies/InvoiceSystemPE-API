using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra reglas de cupones para la plataforma.</summary>
public interface ICuponesService
{
    /// <summary>Lista reglas promocionales configuradas.</summary>
    Task<ApiResponse<IReadOnlyList<CuponPromocionalDetalle>>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Crea una regla promocional sin aplicarla a ninguna orden.</summary>
    Task<ApiResponse<CuponPromocionalDetalle>> CrearAsync(Guid operadorId, SolicitudCuponPromocional solicitud, CancellationToken cancellationToken = default);

    /// <summary>Desactiva una regla sin eliminarla.</summary>
    Task<ApiResponse<bool>> DesactivarAsync(Guid operadorId, Guid idPublico, CancellationToken cancellationToken = default);
}