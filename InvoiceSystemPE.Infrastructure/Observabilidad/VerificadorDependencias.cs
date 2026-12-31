using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Comprueba que la base de datos y el almacenamiento de archivos respondan. Cada comprobación tiene un tiempo máximo,
/// para que la verificación de preparación no se quede esperando a una dependencia caída.
/// </summary>
public sealed class VerificadorDependencias(AppDbContext db, IAlmacenamientoArchivos almacenamiento, ILogger<VerificadorDependencias> logger) : IVerificadorDependencias
{
    /// <summary>Nombre con el que se informa la base de datos.</summary>
    public const string BaseDatos = "baseDatos";

    /// <summary>Nombre con el que se informa el almacenamiento de archivos.</summary>
    public const string Almacenamiento = "almacenamiento";

    /// <summary>
    /// Archivo que se intenta leer para comprobar el almacenamiento. No necesita existir: si no existe, la lectura
    /// devuelve vacío; si no hay acceso (permisos, red), falla.
    /// </summary>
    private const string RutaComprobacion = "salud/comprobacion";

    /// <summary>Tiempo máximo de cada comprobación.</summary>
    private static readonly TimeSpan TiempoMaximo = TimeSpan.FromSeconds(5);

    /// <summary>Comprueba cada dependencia y devuelve si respondió a tiempo.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de cada dependencia, siempre en el mismo orden.</returns>
    public async Task<IReadOnlyList<DependenciaVerificada>> VerificarAsync(CancellationToken cancellationToken = default)
    {
        var baseDatos = await ComprobarAsync(BaseDatos, token => db.Database.CanConnectAsync(token), cancellationToken);
        var archivos = await ComprobarAsync(Almacenamiento, async token =>
        {
            await almacenamiento.LeerAsync(RutaComprobacion, token);
            return true;
        }, cancellationToken);

        return [baseDatos, archivos];
    }

    /// <summary>Ejecuta una comprobación con tiempo máximo; un error o un tiempo agotado cuentan como no disponible.</summary>
    /// <param name="nombre">Nombre de la dependencia.</param>
    /// <param name="comprobacion">Comprobación que devuelve si la dependencia respondió.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de la dependencia.</returns>
    private async Task<DependenciaVerificada> ComprobarAsync(string nombre, Func<CancellationToken, Task<bool>> comprobacion, CancellationToken cancellationToken)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TiempoMaximo);
        bool disponible;

        try
        {
            disponible = await comprobacion(limite.Token);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message058, nombre);
            return new DependenciaVerificada(nombre, false);
        }

        if (!disponible)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message058, nombre);
        }

        return new DependenciaVerificada(nombre, disponible);
    }
}