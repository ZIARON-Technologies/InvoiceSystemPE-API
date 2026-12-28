
namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Evalúa un lote acotado de renovaciones para el entorno de prueba.</summary>
public interface IProcesadorRenovacionesService
{
    /// <summary>Recorre candidatos con cursor y no reenvía intentos tomados o ambiguos.</summary>
    Task<ResultadoLoteRenovaciones> ProcesarLoteAsync(long cursor, CancellationToken cancellationToken = default);
}