using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Expone únicamente al titular los destinos configurados para transferencias.</summary>
public interface IInformacionTransferenciaService
{
    /// <summary>Consulta destinos sin registrar ni aprobar pagos.</summary>
    Task<ApiResponse<InformacionTransferencia>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);
}