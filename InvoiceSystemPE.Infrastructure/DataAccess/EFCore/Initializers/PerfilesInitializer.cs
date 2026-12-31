using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

/// <summary>
/// Pone al día los perfiles de las cuentas creadas antes de separar los permisos (27/12/2026): cada perfil recibe los
/// permisos nuevos equivalentes a los que ya tenía (<see cref="Permisos.Equivalencias"/>), el perfil predefinido
/// "Emisor" pasa a llamarse "Vendedor" y se agregan los perfiles predefinidos que falten. Una cuenta ya actualizada
/// (tiene el perfil predefinido "Contador") no se vuelve a tocar, así que se puede ejecutar en cada inicio.
/// </summary>
public sealed class PerfilesInitializer(AppDbContext contexto) : IPerfilesInitializer
{
    /// <summary>Perfil predefinido que solo existe desde la actualización: marca las cuentas ya actualizadas.</summary>
    public const string PerfilMarca = "Contador";

    /// <summary>Actualiza las cuentas pendientes.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Cantidad de cuentas actualizadas.</returns>
    public async Task<int> ActualizarAsync(CancellationToken cancellationToken = default)
    {
        var cuentas = await contexto.Cuentas.IgnoreQueryFilters()
            .Include(c => c.Perfiles).ThenInclude(p => p.Permisos)
            .Where(c => !c.Perfiles.Any(p => p.EsPredefinido && p.Nombre == PerfilMarca))
            .ToListAsync(cancellationToken);
        foreach (var cuenta in cuentas)
        {
            Actualizar(cuenta);
        }

        if (cuentas.Count > 0)
        {
            await contexto.SaveChangesAsync(cancellationToken);
        }

        return cuentas.Count;
    }

    /// <summary>Equivalencias de permisos, nombre del vendedor y perfiles predefinidos que falten.</summary>
    /// <param name="cuenta">Cuenta con sus perfiles y permisos cargados.</param>
    public static void Actualizar(Cuenta cuenta)
    {
        ArgumentNullException.ThrowIfNull(cuenta);
        foreach (var permisos in cuenta.Perfiles.Where(p => !p.EsAdministrador).Select(p => p.Permisos))
        {
            var codigos = permisos.Select(p => p.Permiso).ToHashSet(StringComparer.Ordinal);
            var nuevos = Permisos.Equivalencias
                .Where(e => codigos.Contains(e.Tenia) && !codigos.Contains(e.Recibe))
                .Select(e => e.Recibe)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            foreach (var codigo in nuevos)
            {
                permisos.Add(new PerfilPermiso { Permiso = codigo });
            }
        }

        var anterior = cuenta.Perfiles.FirstOrDefault(p => p.EsPredefinido && p.Nombre == Permisos.PerfilVendedorAnterior);
        if (anterior is not null && cuenta.Perfiles.All(p => p.Nombre != Permisos.PerfilVendedor))
        {
            anterior.Nombre = Permisos.PerfilVendedor;
            anterior.Descripcion = Permisos.Predefinidos.Single(p => p.Nombre == Permisos.PerfilVendedor).Descripcion;
        }

        foreach (var predefinido in Permisos.Predefinidos.Where(p => cuenta.Perfiles.All(e => e.Nombre != p.Nombre)))
        {
            cuenta.Perfiles.Add(new Perfil
            {
                Nombre = predefinido.Nombre,
                Descripcion = predefinido.Descripcion,
                EsAdministrador = predefinido.EsAdministrador,
                EsPredefinido = true,
                Permisos = [.. predefinido.Permisos.Select(codigo => new PerfilPermiso { Permiso = codigo })]
            });
        }
    }
}