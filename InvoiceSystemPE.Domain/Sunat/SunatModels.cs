using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Lo necesario para firmar y enviar los comprobantes de una empresa: el usuario SOL (secundario, con perfil de
/// emisor electrónico) y el certificado digital con su clave privada.
/// </summary>
/// <param name="SolUser">Usuario SOL sin el RUC (por ejemplo <c>MODDATOS</c> en beta).</param>
/// <param name="SolPassword">Clave del usuario SOL. No se registra en logs ni se guarda en la base de datos.</param>
/// <param name="Certificate">Certificado X.509 con clave privada RSA.</param>
/// <param name="ReleaseCertificate">Indica si el certificado se libera de memoria al terminar de usarlo.</param>
public sealed record SunatCredentials(string SolUser, string SolPassword, X509Certificate2 Certificate, bool ReleaseCertificate = false) : IDisposable
{
    /// <summary>Evita incluir credenciales en representaciones textuales accidentales.</summary>
    public override string ToString()
    {
        return nameof(SunatCredentials);
    }

    /// <summary>Libera el certificado cuando la instancia es propietaria de él.</summary>
    public void Dispose()
    {
        if (ReleaseCertificate)
        {
            Certificate?.Dispose();
        }
    }
}