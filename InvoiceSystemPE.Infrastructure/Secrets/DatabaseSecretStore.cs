using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

using System.Security.Cryptography;
using System.Text;

using Secret = InvoiceSystemPE.Domain.Entities.Secret;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Guarda los secretos en la tabla <c>Secreto</c>, cifrados con ASP.NET Core Data Protection. Cada secreto se cifra con
/// su propio nombre como propósito, así que un valor copiado a otra fila no se puede leer. Las llaves de cifrado viven
/// fuera de la base (<c>DataProtection</c>: carpeta local en desarrollo; Blob Storage protegido por una llave de Key
/// Vault en Azure) y la API y el Worker deben compartirlas: si se pierden, lo guardado ya no se puede descifrar.
/// </summary>
public sealed class DatabaseSecretStore(AppDbContext db, IDataProtectionProvider provider) : ISecretStore
{
    /// <summary>Propósito de Data Protection de los secretos (cambiarlo deja ilegible lo guardado).</summary>
    private const string Purpose = "InvoiceSystemPE.Secrets.v1";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SaveAsync(string name, string value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);

        var encrypted = Protector(name).Protect(Encoding.UTF8.GetBytes(value));
        var secret = await db.Secrets.FirstOrDefaultAsync(s => s.Name == name, cancellationToken);
        if (secret is null)
        {
            db.Secrets.Add(new Secret { Name = name, EncryptedValue = encrypted });
        }
        else
        {
            secret.EncryptedValue = encrypted;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Lee un secreto por nombre o devuelve nulo si no existe.</summary>
    public async Task<string> GetAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var encrypted = await db.Secrets.AsNoTracking().Where(s => s.Name == name).Select(s => s.EncryptedValue).FirstOrDefaultAsync(cancellationToken);
        if (encrypted is null)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(Protector(name).Unprotect(encrypted));
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message131, ex);
        }
    }

    /// <summary>Elimina un secreto que ya no se usa (no falla si no existe).</summary>
    /// <param name="name">Nombre del secreto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    public async Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var secrets = await db.Secrets.Where(s => s.Name == name).ToListAsync(cancellationToken);
        if (secrets.Count > 0)
        {
            db.Secrets.RemoveRange(secrets);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private IDataProtector Protector(string name)
    {
        return provider.CreateProtector(Purpose, name);
    }
}