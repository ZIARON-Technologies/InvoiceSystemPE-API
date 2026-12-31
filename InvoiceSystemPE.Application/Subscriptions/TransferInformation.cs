using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Opciones configuradas para que el titular prepare una transferencia.</summary>
/// <param name="Configured">Indica que la recepción y al menos un destino están configurados.</param>
/// <param name="MaxBytesVoucher">Tamaño máximo configurado para la evidencia.</param>
/// <param name="Accounts">Destinos que la plataforma configuró para sus clientes.</param>
public sealed record TransferInformation(bool Configured, int MaxBytesVoucher, IReadOnlyList<TransferDestinationAccount> Accounts);