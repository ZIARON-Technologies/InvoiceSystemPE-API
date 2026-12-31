using System.Globalization;
using System.Text;
using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Seed;

/// <summary>
/// Lee los scripts de semilla de <c>database/seed</c>, embebidos en este ensamblado, para que las migraciones los
/// ejecuten con <c>migrationBuilder.Sql</c>.
/// </summary>
public static class SeedScript
{
    /// <summary>
    /// Contenido de un script de semilla.
    /// </summary>
    /// <param name="fileName">Nombre del archivo, por ejemplo <c>01-sunat-catalogs.sql</c>.</param>
    /// <returns>El texto SQL del script.</returns>
    public static string Read(string fileName)
    {
        using var stream = typeof(SeedScript).Assembly.GetManifestResourceStream($"Seed.{fileName}")
            ?? throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, AppResponseMessages.TechnicalErrors.Message134, fileName));
        using var reader = new StreamReader(stream, Encoding.UTF8);

        return reader.ReadToEnd();
    }
}