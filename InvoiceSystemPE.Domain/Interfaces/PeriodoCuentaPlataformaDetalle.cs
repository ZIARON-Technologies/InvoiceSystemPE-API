using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Condiciones históricas de un período contratado, sin datos del medio de pago.</summary>
public sealed record PeriodoCuentaPlataformaDetalle(string CodigoPlan, string NombrePlan, CicloFacturacion Ciclo, decimal Importe, string Moneda, DateTime Inicio, DateTime Fin, bool BloqueadoPorPago, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi);