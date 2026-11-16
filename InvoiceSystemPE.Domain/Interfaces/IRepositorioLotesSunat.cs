using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de resúmenes diarios y comunicaciones de baja de la empresa activa.</summary>
public interface IRepositorioLotesSunat
{
    Task<Comprobante?> ObtenerComprobanteAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<int> SiguienteCorrelativoAsync(int empresaId, DateOnly fecha, bool baja, CancellationToken cancellationToken = default);
    void Agregar(ResumenDiario resumen);
    void Agregar(ComunicacionBaja baja);
    Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default);
    Task<LoteSunatDetalle?> ObtenerAsync(string identificador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ResumenDiario>> ListarResumenesPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ComunicacionBaja>> ListarBajasPendientesAsync(DateTime ahora, int maximo, CancellationToken cancellationToken = default);
    Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

/// <summary>Fila de la lista de lotes que se expone al panel, sin datos SOL ni contenido firmado.</summary>
public sealed record LoteSunatResumen(string Identificador, string Tipo, DateOnly FechaReferencia, DateOnly FechaGeneracion,
    EstadoEnvioLote Estado, string? Ticket, string? SunatCodigo, string? SunatMensaje);

/// <summary>Detalle del lote con sus comprobantes asociados.</summary>
public sealed record LoteSunatDetalle(string Identificador, string Tipo, DateOnly FechaReferencia, DateOnly FechaGeneracion,
    EstadoEnvioLote Estado, string? Ticket, string? SunatCodigo, string? SunatMensaje, IReadOnlyList<string> Comprobantes);