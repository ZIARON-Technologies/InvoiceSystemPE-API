namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Información mínima para un único envío de renovación de prueba.</summary>
public sealed record EnvioRenovacionReservado(long IntentoId, Guid OrdenId, int CuentaId, Guid TarjetaId, string TarjetaProtegida, decimal Importe, string Correo)
{
    /// <summary>No revela la referencia cifrada ni el correo en diagnósticos.</summary>
    public override string ToString()
    {
        return nameof(EnvioRenovacionReservado);
    }
}