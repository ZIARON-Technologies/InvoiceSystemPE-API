namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos para un cargo de prueba con tarjeta tokenizada guardada.</summary>
public sealed class SolicitudCargoRecurrentePasarela(Guid ordenId, decimal importe, string correo, string tarjeta)
{
    /// <summary>Orden local que respalda el cargo.</summary>
    public Guid OrdenId { get; } = ordenId;

    /// <summary>Importe en soles validado en el servidor.</summary>
    public decimal Importe { get; } = importe;

    /// <summary>Correo de contacto del titular.</summary>
    public string Correo { get; } = correo;

    /// <summary>Referencia de tarjeta de prueba, recuperada solo para el envío.</summary>
    public string Tarjeta { get; } = tarjeta;

    /// <summary>Evita revelar la referencia en diagnósticos.</summary>
    public override string ToString()
    {
        return nameof(SolicitudCargoRecurrentePasarela);
    }
}