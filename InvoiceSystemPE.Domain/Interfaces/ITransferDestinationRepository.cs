using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta y administra destinos bancarios de la plataforma con auditoría.</summary>
public interface ITransferDestinationRepository
{
    /// <summary>Lista los destinos, con opción de incluir los desactivados.</summary>
    Task<IReadOnlyList<TransferDestination>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>Registra un destino con su auditoría.</summary>
    Task<bool> CreateAsync(TransferDestination destination, AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un destino y registra la auditoría sin eliminar su historial.</summary>
    Task<bool> DeactivateAsync(Guid destinationId, AuditLog audit, CancellationToken cancellationToken = default);
}