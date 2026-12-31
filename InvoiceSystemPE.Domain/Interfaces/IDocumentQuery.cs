using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consulta de RUC y DNI en un servicio externo, para no escribir a mano el nombre ni la dirección del cliente.
/// Es una ayuda: si el servicio no está configurado, falla o no encuentra el documento, devuelve <c>null</c> y el
/// usuario escribe los datos. Nunca bloquea la emisión.
/// </summary>
public interface IDocumentQuery
{
    /// <summary>Busca el documento; <c>null</c> si no se encontró o el servicio no está disponible.</summary>
    /// <param name="documentType">Catálogo 06: 6 RUC o 1 DNI (los demás tipos no se consultan).</param>
    /// <param name="number">Número ya validado.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<DocumentData> QueryAsync(string documentType, string number, CancellationToken cancellationToken = default);
}