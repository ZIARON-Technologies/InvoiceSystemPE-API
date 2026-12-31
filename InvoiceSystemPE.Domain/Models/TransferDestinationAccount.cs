namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos públicos de una cuenta de la plataforma para recibir transferencias.</summary>
public sealed class TransferDestinationAccount
{
    /// <summary>Identificador público del destino configurado.</summary>
    public Guid PublicId { get; set; }

    /// <summary>Código estable de la entidad financiera.</summary>
    public string EntityCode { get; set; }

    /// <summary>Nombre de la entidad financiera.</summary>
    public string Entity { get; set; }

    /// <summary>Nombre del titular que recibirá el pago.</summary>
    public string Holder { get; set; }

    /// <summary>Moneda de la cuenta.</summary>
    public string Currency { get; set; }

    /// <summary>Número de cuenta para transferencias dentro de la entidad.</summary>
    public string AccountNumber { get; set; }

    /// <summary>Código de cuenta interbancaria, si corresponde.</summary>
    public string Cci { get; set; }
}