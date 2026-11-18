using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <summary>
/// Empresa activa de la petición. Por defecto no hay empresa, así que las consultas a datos de empresa
/// no devuelven nada hasta que se establezca una (lo hará la autenticación en la Etapa 4).
/// </summary>
public class EmpresaActual : IEmpresaActual
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? EmpresaId { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool SinFiltro { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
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