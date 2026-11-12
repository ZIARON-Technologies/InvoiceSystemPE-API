using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Empresas emisoras y la cuenta a la que pertenecen.</summary>
public interface IRepositorioEmpresas
{
    /// <summary>Cuenta de la que el usuario es propietario, con sus perfiles; null si no tiene.</summary>
    Task<Cuenta?> ObtenerCuentaPropiaAsync(int usuarioId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRucEnCuentaAsync(int cuentaId, string ruc, CancellationToken cancellationToken = default);

    /// <summary>Agrega la empresa con el acceso de quien la registra.</summary>
    void Agregar(Empresa empresa, EmpresaUsuario acceso);

    void AgregarCuenta(Cuenta cuenta, CuentaUsuario propietario);

    Task<Empresa?> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}