using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Emite los tokens de acceso (JWT) de corta duración.</summary>
public interface IEmisorTokens
{
    /// <summary>
    /// Token para el usuario; si trabaja con una empresa, lleva la empresa, su perfil y sus permisos. Si el usuario
    /// debe cambiar su contraseña, el token solo sirve para eso.
    /// </summary>
    TokenAcceso Emitir(Usuario usuario, AccesoEmpresa? empresa);
}