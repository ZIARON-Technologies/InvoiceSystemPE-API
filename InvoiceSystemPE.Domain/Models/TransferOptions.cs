namespace InvoiceSystemPE.Domain.Models;

/// <summary>Configuración de recepción de vouchers de transferencia.</summary>
public sealed class TransferOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Transfer";

    /// <summary>Indica si se reciben vouchers.</summary>
    public bool Enabled { get; set; }

    /// <summary>Tamaño máximo del formulario completo en bytes, incluyendo los campos y encabezados multipart.</summary>
    public int MaxVoucherRequestBytes { get; set; }

    /// <summary>Tamaño máximo permitido en bytes.</summary>
    public int MaxBytesVoucher { get; set; }
}