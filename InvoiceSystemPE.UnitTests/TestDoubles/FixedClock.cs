namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>
/// Reloj que avanza solo cuando la prueba lo pide.
/// </summary>
internal sealed class FixedClock(DateTime now) : TimeProvider
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Now { get; set; } = now;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public override DateTimeOffset GetUtcNow()
    {
        return new(Now, TimeSpan.Zero);
    }
}