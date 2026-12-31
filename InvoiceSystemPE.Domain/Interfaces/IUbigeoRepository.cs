using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Ubigeos del INEI (tabla maestra <c>Ubigeo</c>).</summary>
public interface IUbigeoRepository
{
    /// <summary>
    /// Busca por nombre de distrito, provincia o departamento (sin tildes ni mayúsculas) o por código.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<Ubigeo>> SearchAsync(string text, int max, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Ubigeo> GetAsync(string code, CancellationToken cancellationToken = default);
}