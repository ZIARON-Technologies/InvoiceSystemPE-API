namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Marca las entidades que pertenecen a una empresa (RUC emisor).
/// El contexto de datos les aplica un filtro automático por empresa.
/// </summary>
public interface IPerteneceAEmpresa
{
    int EmpresaId { get; set; }
}
