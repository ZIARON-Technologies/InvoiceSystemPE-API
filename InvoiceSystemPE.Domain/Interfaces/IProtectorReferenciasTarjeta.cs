namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Protege referencias reutilizables de pasarela vinculándolas a una cuenta y tarjeta.</summary>
public interface IProtectorReferenciasTarjeta
{
    /// <summary>Cifra una referencia de cliente o tarjeta en el contexto indicado.</summary>
    string Proteger(int cuentaId, Guid tarjetaId, bool esCliente, string referencia);

    /// <summary>Recupera la referencia solo con el contexto original.</summary>
    string Desproteger(int cuentaId, Guid tarjetaId, bool esCliente, string protegido);
}