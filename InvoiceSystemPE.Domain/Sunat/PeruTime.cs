namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Hora oficial del Perú (UTC−5, sin horario de verano desde 1994). Es la que va en el XML: SUNAT compara la
/// fecha de emisión con su propia fecha para los plazos de envío.
/// </summary>
public static class PeruTime
{
    /// <summary>
    /// Diferencia con UTC.
    /// </summary>
    public static readonly TimeSpan DifferenceUtc = TimeSpan.FromHours(-5);

    /// <summary>Fecha y hora actual del Perú, sin zona (<see cref="DateTimeKind.Unspecified"/>), lista para guardar.</summary>
    /// <param name="clock">Reloj del sistema; en las pruebas se usa uno fijo.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DateTime Now(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        return DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime + DifferenceUtc, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Fecha actual del Perú.
    /// </summary>
    /// <param name="clock">Valor de entrada 'clock'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DateOnly Today(TimeProvider clock)
    {
        return DateOnly.FromDateTime(Now(clock));
    }

    /// <summary>Devuelve los límites UTC del mes calendario peruano, con fin exclusivo.</summary>
    public static (DateTime FromUtc, DateTime UntilUtc) CurrentMonthUtc(TimeProvider clock)
    {
        var current = Now(clock);
        var start = new DateTime(current.Year, current.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);

        return (DateTime.SpecifyKind(start - DifferenceUtc, DateTimeKind.Utc), DateTime.SpecifyKind(start.AddMonths(1) - DifferenceUtc, DateTimeKind.Utc));
    }
}