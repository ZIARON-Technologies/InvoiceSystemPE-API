namespace InvoiceSystemPE.Domain.Models;

/// <summary>Indicadores operativos de la plataforma en un instante UTC.</summary>
/// <param name="QueriedAt">Instante UTC de la consulta.</param>
/// <param name="ActiveAccounts">Cuentas habilitadas.</param>
/// <param name="InTest">Cuentas con período de prueba vigente.</param>
/// <param name="ActivePlans">Cuentas con plan pagado vigente.</param>
/// <param name="Expired">Cuentas con prueba o plan vencidos.</param>
/// <param name="Canceled">Cuentas con suscripción cancelada.</param>
/// <param name="Suspended">Cuentas suspendidas por incidencias de pago.</param>
/// <param name="WithoutSubscription">Cuentas sin suscripción iniciada.</param>
/// <param name="PendingVouchers">Vouchers pendientes de revisión.</param>
/// <param name="AttemptsWithoutApply">Intentos online que aún no tienen un período aplicado.</param>
/// <param name="AmbiguousAttempts">Intentos online con resultado desconocido.</param>
/// <param name="MonthAppliedPeriods">Cantidad de períodos contratados que ya iniciaron durante el mes UTC, incluidos los gratuitos.</param>
/// <param name="MonthAppliedPeriodAmount">Suma en soles de esos períodos iniciados; no es ingreso conciliado ni considera reembolsos.</param>
public sealed record PlatformSummary(DateTime QueriedAt, int ActiveAccounts, int InTest, int ActivePlans, int Expired, int Canceled, int Suspended, int WithoutSubscription, int PendingVouchers, int AttemptsWithoutApply, int AmbiguousAttempts, int MonthAppliedPeriods, decimal MonthAppliedPeriodAmount);