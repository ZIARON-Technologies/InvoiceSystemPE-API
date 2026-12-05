namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos públicos de una cuenta de la plataforma para recibir transferencias.</summary>
public sealed class CuentaDestinoTransferencia
{
    /// <summary>Identificador público del destino configurado.</summary>
    public Guid IdPublico { get; set; }

    /// <summary>Código estable de la entidad financiera.</summary>
    public string CodigoEntidad { get; set; }

    /// <summary>Nombre de la entidad financiera.</summary>
    public string Entidad { get; set; }

    /// <summary>Nombre del titular que recibirá el pago.</summary>
    public string Titular { get; set; }

    /// <summary>Moneda de la cuenta.</summary>
    public string Moneda { get; set; }

    /// <summary>Número de cuenta para transferencias dentro de la entidad.</summary>
    public string NumeroCuenta { get; set; }

    /// <summary>Código de cuenta interbancaria, si corresponde.</summary>
    public string Cci { get; set; }
}