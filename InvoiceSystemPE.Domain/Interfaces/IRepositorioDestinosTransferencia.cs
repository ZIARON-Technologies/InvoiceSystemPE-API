using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta y administra destinos bancarios de la plataforma con auditoría.</summary>
public interface IRepositorioDestinosTransferencia
{
    /// <summary>Lista los destinos, con opción de incluir los desactivados.</summary>
    Task<IReadOnlyList<DestinoTransferencia>> ListarAsync(bool incluirInactivos, CancellationToken cancellationToken = default);

    /// <summary>Registra un destino con su auditoría.</summary>
    Task<bool> CrearAsync(DestinoTransferencia destino, Auditoria auditoria, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un destino y registra la auditoría sin eliminar su historial.</summary>
    Task<bool> DesactivarAsync(Guid destinoId, Auditoria auditoria, CancellationToken cancellationToken = default);
}