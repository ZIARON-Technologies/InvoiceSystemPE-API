namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Marca las entidades que pertenecen a una empresa (RUC emisor).
/// El contexto de datos les aplica un filtro automático por empresa.
/// </summary>
public interface ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    int CompanyId
    {
        get; set;
    }
}