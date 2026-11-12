using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Series de numeración de la empresa activa (el filtro por empresa lo aplica el contexto de datos).</summary>
public interface IRepositorioSeries
{
    /// <summary>Todas las series, ordenadas por tipo de documento y código.</summary>
    Task<List<Serie>> ListarAsync(string? tipoDocumento, CancellationToken cancellationToken = default);

    /// <summary>La serie del tipo y código indicados (con seguimiento de cambios), o <c>null</c>.</summary>
    Task<Serie?> ObtenerAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default);

    /// <summary>Si la serie ya tiene algún comprobante emitido.</summary>
    Task<bool> TieneComprobantesAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suma 1 al último número de la serie y devuelve el nuevo número. Debe llamarse dentro de una transacción
    /// (<see cref="IRepositorioComprobantes.IniciarTransaccionAsync"/>): la fila de la serie queda bloqueada hasta
    /// confirmar, así dos emisiones a la vez nunca toman el mismo número, y si la emisión falla el número se libera
    /// (no quedan saltos).
    /// </summary>
    Task<int> TomarSiguienteNumeroAsync(int serieId, CancellationToken cancellationToken = default);

    void Agregar(Serie serie);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}