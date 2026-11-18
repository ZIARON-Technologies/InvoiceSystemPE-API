using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Ubigeos del INEI (tabla maestra <c>Ubigeo</c>).</summary>
public interface IUbigeos
{
    /// <summary>
    /// Busca por nombre de distrito, provincia o departamento (sin tildes ni mayúsculas) o por código.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<Ubigeo>> BuscarAsync(string texto, int maximo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Ubigeo> ObtenerAsync(string codigo, CancellationToken cancellationToken = default);
}