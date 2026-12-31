using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using System.Globalization;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>Protege referencias de pago con Data Protection y aislamiento por cuenta y tarjeta.</summary>
public sealed class ProtectorReferenciasTarjeta(IDataProtectionProvider proveedor) : IProtectorReferenciasTarjeta
{
    /// <inheritdoc />
    public string Proteger(int cuentaId, Guid tarjetaId, bool esCliente, string referencia)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(referencia);
        return CrearProtector(cuentaId, tarjetaId, esCliente).Protect(referencia);
    }

    /// <inheritdoc />
    public string Desproteger(int cuentaId, Guid tarjetaId, bool esCliente, string protegido)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protegido);
        return CrearProtector(cuentaId, tarjetaId, esCliente).Unprotect(protegido);
    }

    private IDataProtector CrearProtector(int cuentaId, Guid tarjetaId, bool esCliente)
    {
        if (cuentaId <= 0 || tarjetaId == Guid.Empty)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message108);
        }

        return proveedor.CreateProtector("InvoiceSystemPE.Pagos.Referencias.v1", cuentaId.ToString(CultureInfo.InvariantCulture), tarjetaId.ToString("N"), esCliente ? "cliente" : "tarjeta");
    }
}