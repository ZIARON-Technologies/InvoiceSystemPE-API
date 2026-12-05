using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Autorización y token temporal de prueba; no incluye datos completos de tarjeta.</summary>
public sealed record SolicitudTarjetaPago(Guid ClaveIdempotencia, bool AceptaCondiciones, string VersionCondiciones, string Token, DatosClientePasarela Contacto, string HuellaCondiciones = null)
{
    /// <summary>Evita exponer el token en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(SolicitudTarjetaPago);
    }
}