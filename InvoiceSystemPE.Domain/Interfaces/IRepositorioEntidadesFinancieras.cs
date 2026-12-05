using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Catálogo de entidades donde se reciben transferencias.</summary>
public interface IRepositorioEntidadesFinancieras
{
    /// <summary>Busca una entidad activa por código estable.</summary>
    Task<EntidadFinanciera> ObtenerActivaAsync(string codigo, CancellationToken cancellationToken = default);

    /// <summary>Busca una entidad por su código estable, incluso si fue desactivada.</summary>
    Task<EntidadFinanciera> ObtenerPorCodigoAsync(string codigo, CancellationToken cancellationToken = default);

    /// <summary>Lista las entidades del catálogo.</summary>
    Task<IReadOnlyList<EntidadFinanciera>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Agrega una entidad y registra la acción en una sola operación.</summary>
    Task<bool> CrearAsync(EntidadFinanciera entidad, Auditoria auditoria, CancellationToken cancellationToken = default);

    /// <summary>Cambia el nombre o la disponibilidad sin modificar el código estable.</summary>
    Task<bool> ActualizarAsync(Guid idPublico, string nombre, bool activa, Auditoria auditoria, CancellationToken cancellationToken = default);
}