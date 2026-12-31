namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Identificador tokenizado y datos mínimos mostrables de una tarjeta de prueba.</summary>
public sealed record TarjetaPasarela(string Id, string ClienteId, string Marca, string UltimosCuatro, bool Activa = true)
{
    /// <summary>No expone identificadores reutilizables en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(TarjetaPasarela);
    }
}