namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Hora oficial del Perú (UTC−5, sin horario de verano desde 1994). Es la que va en el XML: SUNAT compara la
/// fecha de emisión con su propia fecha para los plazos de envío.
/// </summary>
public static class HoraPeru
{
    /// <summary>
    /// Diferencia con UTC.
    /// </summary>
    public static readonly TimeSpan DiferenciaUtc = TimeSpan.FromHours(-5);

    /// <summary>Fecha y hora actual del Perú, sin zona (<see cref="DateTimeKind.Unspecified"/>), lista para guardar.</summary>
    /// <param name="reloj">Reloj del sistema; en las pruebas se usa uno fijo.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DateTime Ahora(TimeProvider reloj)
    {
        ArgumentNullException.ThrowIfNull(reloj);

        return DateTime.SpecifyKind(reloj.GetUtcNow().UtcDateTime + DiferenciaUtc, DateTimeKind.Unspecified);
    }

    /// <summary>
    /// Fecha actual del Perú.
    /// </summary>
    /// <param name="reloj">Valor de entrada 'reloj'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DateOnly Hoy(TimeProvider reloj)
    {
        return DateOnly.FromDateTime(Ahora(reloj));
    }

    /// <summary>Devuelve los límites UTC del mes calendario peruano, con fin exclusivo.</summary>
    public static (DateTime DesdeUtc, DateTime HastaUtc) MesActualUtc(TimeProvider reloj)
    {
        var actual = Ahora(reloj);
        var inicio = new DateTime(actual.Year, actual.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);

        return (DateTime.SpecifyKind(inicio - DiferenciaUtc, DateTimeKind.Utc), DateTime.SpecifyKind(inicio.AddMonths(1) - DiferenciaUtc, DateTimeKind.Utc));
    }
}