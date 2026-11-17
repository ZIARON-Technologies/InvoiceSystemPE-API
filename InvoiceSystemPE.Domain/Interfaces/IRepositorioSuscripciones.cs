using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Estado comercial de cuentas y consumos para aplicar límites sin duplicar consultas.</summary>
public interface IRepositorioSuscripciones
{
    Task<Suscripcion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default);
    Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, CancellationToken cancellationToken = default);
}