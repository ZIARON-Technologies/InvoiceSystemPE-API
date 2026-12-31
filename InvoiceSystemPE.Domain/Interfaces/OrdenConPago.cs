using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Orden y registros de pago relacionados para consulta de la cuenta titular.</summary>
public sealed record OrdenConPago(OrdenContratacion Orden, IntentoPago Intento, PagoVerificado Pago, PeriodoContratado Periodo, RedencionCupon Redencion = null, VoucherTransferencia Voucher = null);