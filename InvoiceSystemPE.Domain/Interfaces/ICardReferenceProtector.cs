namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Protege referencias reutilizables de pasarela vinculándolas a una cuenta y tarjeta.</summary>
public interface ICardReferenceProtector
{
    /// <summary>Cifra una referencia de cliente o tarjeta en el contexto indicado.</summary>
    string Protect(int accountId, Guid cardId, bool isCustomer, string reference);

    /// <summary>Recupera la referencia solo con el contexto original.</summary>
    string Unprotect(int accountId, Guid cardId, bool isCustomer, string protectedValue);
}