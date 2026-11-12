using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Ubigeos del INEI (tabla maestra <c>Ubigeo</c>).</summary>
public interface IUbigeos
{
    /// <summary>Busca por nombre de distrito, provincia o departamento (sin tildes ni mayúsculas) o por código.</summary>
    Task<IReadOnlyList<Ubigeo>> BuscarAsync(string texto, int maximo, CancellationToken cancellationToken = default);

    Task<Ubigeo?> ObtenerAsync(string codigo, CancellationToken cancellationToken = default);
}