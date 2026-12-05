using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Opciones configuradas para que el titular prepare una transferencia.</summary>
/// <param name="Configurada">Indica que la recepción y al menos un destino están configurados.</param>
/// <param name="MaxBytesVoucher">Tamaño máximo configurado para la evidencia.</param>
/// <param name="Cuentas">Destinos que la plataforma configuró para sus clientes.</param>
public sealed record InformacionTransferencia(bool Configurada, int MaxBytesVoucher, IReadOnlyList<CuentaDestinoTransferencia> Cuentas);