namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Empresa con la que trabaja la petición en curso (aislamiento entre empresas).
/// </summary>
public interface ICurrentCompany
{
    /// <summary>Empresa activa. Si es <c>null</c> y <see cref="WithoutFilter"/> es falso, las consultas no devuelven datos de ninguna empresa.</summary>
    int? CompanyId
    {
        get;
    }

    /// <summary>
    /// Solo para procesos internos (Worker) que deben recorrer todas las empresas.
    /// </summary>
    bool WithoutFilter
    {
        get;
    }
}