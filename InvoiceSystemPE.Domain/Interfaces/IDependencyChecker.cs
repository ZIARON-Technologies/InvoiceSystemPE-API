using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Comprueba que las dependencias externas de la aplicación respondan (la base de datos y, en la nube, el
/// almacenamiento y los secretos). Lo usa la verificación de preparación <c>/api/health/ready</c>.
/// </summary>
public interface IDependencyChecker
{
    /// <summary>Comprueba cada dependencia y devuelve si respondió a tiempo.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de cada dependencia, siempre en el mismo orden.</returns>
    Task<IReadOnlyList<CheckedDependency>> VerifyAsync(CancellationToken cancellationToken = default);
}