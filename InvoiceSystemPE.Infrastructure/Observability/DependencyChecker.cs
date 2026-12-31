using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.Extensions.Logging;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Observability;

/// <summary>
/// Comprueba que la base de datos y el almacenamiento de archivos respondan. Cada comprobación tiene un tiempo máximo,
/// para que la verificación de preparación no se quede esperando a una dependencia caída.
/// </summary>
public sealed class DependencyChecker(AppDbContext db, IFileStorage storage, ILogger<DependencyChecker> logger) : IDependencyChecker
{
    /// <summary>Nombre con el que se informa la base de datos.</summary>
    public const string DataBase = "dataBase";

    /// <summary>Nombre con el que se informa el almacenamiento de archivos.</summary>
    public const string Storage = "storage";

    /// <summary>
    /// Archivo que se intenta leer para comprobar el almacenamiento. No necesita existir: si no existe, la lectura
    /// devuelve vacío; si no hay acceso (permisos, red), falla.
    /// </summary>
    private const string CheckPath = "salud/comprobacion";

    /// <summary>Tiempo máximo de cada comprobación.</summary>
    private static readonly TimeSpan MaxTime = TimeSpan.FromSeconds(5);

    /// <summary>Comprueba cada dependencia y devuelve si respondió a tiempo.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de cada dependencia, siempre en el mismo orden.</returns>
    public async Task<IReadOnlyList<CheckedDependency>> VerifyAsync(CancellationToken cancellationToken = default)
    {
        var dataBase = await CheckAsync(DataBase, token => db.Database.CanConnectAsync(token), cancellationToken);
        var files = await CheckAsync(Storage, async token =>
        {
            await storage.ReadAsync(CheckPath, token);
            return true;
        }, cancellationToken);

        return [dataBase, files];
    }

    /// <summary>Ejecuta una comprobación con tiempo máximo; un error o un tiempo agotado cuentan como no disponible.</summary>
    /// <param name="name">Nombre de la dependencia.</param>
    /// <param name="check">Comprobación que devuelve si la dependencia respondió.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de la dependencia.</returns>
    private async Task<CheckedDependency> CheckAsync(string name, Func<CancellationToken, Task<bool>> check, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(MaxTime);
        bool available;

        try
        {
            available = await check(limit.Token);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message058, name);
            return new CheckedDependency(name, false);
        }

        if (!available)
        {
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message058, name);
        }

        return new CheckedDependency(name, available);
    }
}