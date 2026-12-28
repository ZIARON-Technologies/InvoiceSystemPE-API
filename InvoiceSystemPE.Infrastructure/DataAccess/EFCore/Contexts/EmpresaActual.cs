namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <summary>
/// Empresa activa de la petición. Por defecto no hay empresa, así que las consultas a datos de empresa
/// no devuelven nada hasta que se establezca una (el middleware de empresa activa, la API key o el Worker).
/// </summary>
public sealed class EmpresaActual : IControlEmpresaActual
{
    /// <summary>Empresa activa; <c>null</c> mientras no se establezca una.</summary>
    public int? EmpresaId { get; private set; }

    /// <summary>Verdadero cuando un proceso interno quitó el filtro para recorrer todas las empresas.</summary>
    public bool SinFiltro { get; private set; }

    /// <summary>Fija la empresa activa: desde aquí las consultas solo devuelven datos de esa empresa.</summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    public void Establecer(int empresaId)
    {
        EmpresaId = empresaId;
        SinFiltro = false;
    }

    /// <summary>
    /// Solo para procesos internos que recorren todas las empresas (Worker).
    /// </summary>
    public void QuitarFiltro()
    {
        SinFiltro = true;
    }
}