using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Gestiona las condiciones de renovación voluntaria por cuenta.</summary>
public interface IRepositorioAutorizacionesRenovacion
{
    /// <summary>Consulta la autorización vigente de una cuenta.</summary>
    Task<AutorizacionRenovacion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>Registra las condiciones solo si coinciden con el período, precio y tarjeta actuales.</summary>
#pragma warning disable S107
    Task<AutorizacionRenovacion> RegistrarAsync(int cuentaId, Guid tarjetaId, Guid usuarioId, string codigoPlan, string ciclo, decimal importe, string moneda, string version, DateTime ahora, byte[] texto, string huella, string url, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Revoca la autorización de la cuenta y conserva el historial.</summary>
    Task<ResultadoRevocacionRenovacion> RevocarAsync(int cuentaId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default);
}