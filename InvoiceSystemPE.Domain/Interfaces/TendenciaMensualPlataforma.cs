namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Indicadores de un mes calendario de Perú para ver cómo va el negocio.</summary>
/// <param name="Anio">Año.</param>
/// <param name="Mes">Mes (1 a 12).</param>
/// <param name="CuentasNuevas">Cuentas registradas en el mes.</param>
/// <param name="PrimerasContrataciones">Cuentas cuyo primer plan pagado empezó en el mes.</param>
/// <param name="VencidasSinRenovar">Cuentas cuyo último plan pagado terminó en el mes sin un período siguiente.</param>
/// <param name="PeriodosAplicados">Períodos pagados que empezaron en el mes (soles).</param>
/// <param name="ImportePeriodos">Importe de esos períodos en soles; no es ingreso conciliado.</param>
/// <param name="CobradoPasarela">Pagos verificados con la pasarela en soles, menos lo devuelto.</param>
public sealed record TendenciaMensualPlataforma(int Anio, int Mes, int CuentasNuevas, int PrimerasContrataciones, int VencidasSinRenovar, int PeriodosAplicados, decimal ImportePeriodos, decimal CobradoPasarela);