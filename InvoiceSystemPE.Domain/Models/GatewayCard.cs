namespace InvoiceSystemPE.Domain.Models;

/// <summary>Identificador tokenizado y datos mínimos mostrables de una tarjeta de prueba.</summary>
public sealed record GatewayCard(string Id, string CustomerId, string Brand, string LastFour, bool Active = true)
{
    /// <summary>No expone identificadores reutilizables en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(GatewayCard);
    }
}