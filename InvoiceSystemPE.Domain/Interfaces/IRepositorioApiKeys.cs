using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Claves de integración de una empresa. Solo se persiste su hash.</summary>
public interface IRepositorioApiKeys
{
    Task<List<ApiKey>> ListarAsync(int empresaId, CancellationToken cancellationToken = default);
    Task<ApiKey> ObtenerAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default);
    void Agregar(ApiKey apiKey);
    void Auditar(Auditoria auditoria);
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}