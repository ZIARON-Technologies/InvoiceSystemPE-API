using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Guarda los secretos en la tabla <c>Secreto</c>, cifrados con ASP.NET Core Data Protection. Cada secreto se cifra con
/// su propio nombre como propósito, así que un valor copiado a otra fila no se puede leer. Las llaves de cifrado viven
/// fuera de la base (<c>ProteccionDatos</c>: carpeta local en desarrollo; Blob Storage protegido por una llave de Key
/// Vault en Azure) y la API y el Worker deben compartirlas: si se pierden, lo guardado ya no se puede descifrar.
/// </summary>
public sealed class AlmacenSecretosBaseDatos(AppDbContext db, IDataProtectionProvider proveedor) : IAlmacenSecretos
{
    /// <summary>Propósito de Data Protection de los secretos (cambiarlo deja ilegible lo guardado).</summary>
    private const string Proposito = "InvoiceSystemPE.Secretos.v1";

    /// <inheritdoc />
    public async Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        ArgumentNullException.ThrowIfNull(valor);

        var cifrado = Protector(nombre).Protect(Encoding.UTF8.GetBytes(valor));
        var secreto = await db.Secretos.FirstOrDefaultAsync(s => s.Nombre == nombre, cancellationToken);
        if (secreto is null)
        {
            db.Secretos.Add(new Secreto { Nombre = nombre, ValorCifrado = cifrado });
        }
        else
        {
            secreto.ValorCifrado = cifrado;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string> ObtenerAsync(string nombre, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        var cifrado = await db.Secretos.AsNoTracking().Where(s => s.Nombre == nombre).Select(s => s.ValorCifrado).FirstOrDefaultAsync(cancellationToken);
        if (cifrado is null)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(Protector(nombre).Unprotect(cifrado));
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message131, ex);
        }
    }

    /// <inheritdoc />
    public async Task EliminarAsync(string nombre, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);

        var secretos = await db.Secretos.Where(s => s.Nombre == nombre).ToListAsync(cancellationToken);
        if (secretos.Count > 0)
        {
            db.Secretos.RemoveRange(secretos);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private IDataProtector Protector(string nombre)
    {
        return proveedor.CreateProtector(Proposito, nombre);
    }
}