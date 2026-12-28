using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

/// <summary>
/// Contrato para fijar la empresa activa de la petición. Solo lo usan quienes deciden qué empresa se consulta (el
/// middleware de empresa activa, la autenticación con API key y los procesos del Worker); el resto del código solo lee
/// la empresa activa con <see cref="IEmpresaActual"/>.
/// </summary>
public interface IControlEmpresaActual : IEmpresaActual
{
    /// <summary>Fija la empresa activa: desde aquí las consultas solo devuelven datos de esa empresa.</summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    void Establecer(int empresaId);

    /// <summary>Quita el filtro por empresa. Solo para procesos internos que recorren todas las empresas (Worker).</summary>
    void QuitarFiltro();
}