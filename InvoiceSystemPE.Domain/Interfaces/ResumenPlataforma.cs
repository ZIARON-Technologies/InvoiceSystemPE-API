namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Indicadores operativos de la plataforma en un instante UTC.</summary>
/// <param name="ConsultadoEl">Instante UTC de la consulta.</param>
/// <param name="CuentasActivas">Cuentas habilitadas.</param>
/// <param name="EnPrueba">Cuentas con período de prueba vigente.</param>
/// <param name="PlanesActivos">Cuentas con plan pagado vigente.</param>
/// <param name="Vencidas">Cuentas con prueba o plan vencidos.</param>
/// <param name="Canceladas">Cuentas con suscripción cancelada.</param>
/// <param name="Suspendidas">Cuentas suspendidas por incidencias de pago.</param>
/// <param name="SinSuscripcion">Cuentas sin suscripción iniciada.</param>
/// <param name="VouchersPendientes">Vouchers pendientes de revisión.</param>
/// <param name="IntentosSinAplicar">Intentos online que aún no tienen un período aplicado.</param>
/// <param name="IntentosAmbiguos">Intentos online con resultado desconocido.</param>
/// <param name="PeriodosAplicadosMes">Cantidad de períodos contratados que ya iniciaron durante el mes UTC, incluidos los gratuitos.</param>
/// <param name="ImportePeriodosAplicadosMes">Suma en soles de esos períodos iniciados; no es ingreso conciliado ni considera reembolsos.</param>
public sealed record ResumenPlataforma(DateTime ConsultadoEl, int CuentasActivas, int EnPrueba, int PlanesActivos, int Vencidas, int Canceladas, int Suspendidas, int SinSuscripcion, int VouchersPendientes, int IntentosSinAplicar, int IntentosAmbiguos, int PeriodosAplicadosMes, decimal ImportePeriodosAplicadosMes);