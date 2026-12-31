namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consulta de los códigos de retorno de SUNAT guardados en la tabla maestra.
/// </summary>
public interface ISunatResponseCodeRepository
{
    /// <summary>
    /// Descripción oficial de SUNAT para un código activo.
    /// </summary>
    /// <param name="code">Código normalizado de cuatro dígitos ("0100").</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La descripción, o <c>null</c> si el código no está en la tabla.</returns>
    Task<string> GetDescriptionAsync(string code, CancellationToken cancellationToken = default);
}