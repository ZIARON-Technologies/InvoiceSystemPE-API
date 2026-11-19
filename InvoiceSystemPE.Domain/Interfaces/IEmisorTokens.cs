using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Emite los tokens de acceso (JWT) de corta duración.
/// </summary>
public interface IEmisorTokens
{
    /// <summary>
    /// Token para el usuario; si trabaja con una empresa, lleva la empresa, su perfil y sus permisos. Si el usuario
    /// debe cambiar su contraseña, el token solo sirve para eso.
    /// </summary>
    /// <param name="usuario">Usuario de la sesión.</param>
    /// <param name="empresa">Empresa activa, o null si aún no eligió (o no tiene) una.</param>
    /// <param name="sesion">Identificador de la sesión (<see cref="TokenRefresco.Sesion"/>), para cerrarla al instante.</param>
    /// <param name="reautenticadoEl">
    /// Momento (UTC) en que el usuario volvió a confirmar su contraseña, si el token se emite por una
    /// reautenticación; habilita las acciones críticas por unos minutos.
    /// </param>
    /// <returns>El resultado de la operación.</returns>
    TokenAcceso Emitir(Usuario usuario, AccesoEmpresa empresa, Guid sesion, DateTime? reautenticadoEl = null);
}