using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.DataProtection;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>Protege semillas MFA mediante ASP.NET Core Data Protection antes de guardarlas en la base de datos.</summary>
public sealed class ProtectorDatosSensibles(IDataProtectionProvider proveedor) : IProtectorDatosSensibles
{
    private readonly IDataProtector _protector = proveedor.CreateProtector("InvoiceSystemPE.Seguridad.Mfa.v1");

    /// <inheritdoc />
    public string Proteger(string valor)
    {
        return _protector.Protect(valor);
    }

    /// <inheritdoc />
    public string Desproteger(string valorProtegido)
    {
        return _protector.Unprotect(valorProtegido);
    }
}