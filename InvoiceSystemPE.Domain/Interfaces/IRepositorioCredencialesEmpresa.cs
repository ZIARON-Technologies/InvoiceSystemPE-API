using InvoiceSystemPE.Domain.Entities;
namespace InvoiceSystemPE.Domain.Interfaces;

public interface IRepositorioCredencialesEmpresa { Task<EmpresaCredencial> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default); void Agregar(EmpresaCredencial credencial); Task GuardarCambiosAsync(CancellationToken cancellationToken = default); }