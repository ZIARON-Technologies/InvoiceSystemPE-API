namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Empresa con la que trabaja la petición en curso (aislamiento entre empresas).
/// </summary>
public interface IEmpresaActual
{
    /// <summary>Empresa activa. Si es <c>null</c> y <see cref="SinFiltro"/> es falso, las consultas no devuelven datos de ninguna empresa.</summary>
    int? EmpresaId
    {
        get;
    }

    /// <summary>
    /// Solo para procesos internos (Worker) que deben recorrer todas las empresas.
    /// </summary>
    bool SinFiltro
    {
        get;
    }
}