namespace InvoiceSystemPE.Domain.Models;

/// <summary>Indicadores de un mes calendario de Perú para ver cómo va el negocio.</summary>
/// <param name="Year">Año.</param>
/// <param name="Month">Mes (1 a 12).</param>
/// <param name="NewAccounts">Cuentas registradas en el mes.</param>
/// <param name="FirstSubscriptions">Cuentas cuyo primer plan pagado empezó en el mes.</param>
/// <param name="ExpiredWithoutRenew">Cuentas cuyo último plan pagado terminó en el mes sin un período siguiente.</param>
/// <param name="AppliedPeriods">Períodos pagados que empezaron en el mes (soles).</param>
/// <param name="PeriodAmount">Importe de esos períodos en soles; no es ingreso conciliado.</param>
/// <param name="GatewayCharged">Pagos verificados con la pasarela en soles, menos lo devuelto.</param>
public sealed record PlatformMonthlyTrend(int Year, int Month, int NewAccounts, int FirstSubscriptions, int ExpiredWithoutRenew, int AppliedPeriods, decimal PeriodAmount, decimal GatewayCharged);