using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>
/// Perfiles con los que nace cada cuenta (Administrador, Emisor y Solo lectura).
/// </summary>
public static class PerfilesPredefinidos
{

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public static List<Perfil> Crear()
    {
        return Permisos.Predefinidos.Select(p => new Perfil
        {
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            EsAdministrador = p.EsAdministrador,
            EsPredefinido = true,
            Permisos = p.Permisos.Select(codigo => new PerfilPermiso { Permiso = codigo }).ToList()
        }).ToList();
    }

    /// <summary>
    /// Agrega a la cuenta los perfiles predefinidos que le falten (por nombre).
    /// </summary>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    public static void Completar(Cuenta cuenta)
    {
        foreach (var perfil in Crear().Where(p => cuenta.Perfiles.All(e => e.Nombre != p.Nombre)))
        {
            cuenta.Perfiles.Add(perfil);
        }
    }
}