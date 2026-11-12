using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Perfiles con los que nace cada cuenta (Administrador, Emisor y Solo lectura).</summary>
public static class PerfilesPredefinidos
{
    public static List<Perfil> Crear() =>
        Permisos.Predefinidos.Select(p => new Perfil
        {
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            EsAdministrador = p.EsAdministrador,
            EsPredefinido = true,
            Permisos = p.Permisos.Select(codigo => new PerfilPermiso { Permiso = codigo }).ToList()
        }).ToList();

    /// <summary>Agrega a la cuenta los perfiles predefinidos que le falten (por nombre).</summary>
    public static void Completar(Cuenta cuenta)
    {
        foreach (var perfil in Crear().Where(p => cuenta.Perfiles.All(e => e.Nombre != p.Nombre)))
        {
            cuenta.Perfiles.Add(perfil);
        }
    }
}