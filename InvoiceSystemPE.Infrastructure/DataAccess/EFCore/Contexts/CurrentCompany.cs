namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <summary>
/// Empresa activa de la petición. Por defecto no hay empresa, así que las consultas a datos de empresa
/// no devuelven nada hasta que se establezca una (el middleware de empresa activa, la API key o el Worker).
/// </summary>
public sealed class CurrentCompany : ICurrentCompanyControl
{
    /// <summary>Empresa activa; <c>null</c> mientras no se establezca una.</summary>
    public int? CompanyId { get; private set; }

    /// <summary>Verdadero cuando un proceso interno quitó el filtro para recorrer todas las empresas.</summary>
    public bool WithoutFilter { get; private set; }

    /// <summary>Fija la empresa activa: desde aquí las consultas solo devuelven datos de esa empresa.</summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    public void Set(int companyId)
    {
        CompanyId = companyId;
        WithoutFilter = false;
    }

    /// <summary>
    /// Solo para procesos internos que recorren todas las empresas (Worker).
    /// </summary>
    public void RemoveFilter()
    {
        WithoutFilter = true;
    }
}