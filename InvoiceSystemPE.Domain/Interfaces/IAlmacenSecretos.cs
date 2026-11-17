namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Almacén externo de secretos. Ningún secreto se persiste en SQL.</summary>
public interface IAlmacenSecretos
{
    Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default);
}