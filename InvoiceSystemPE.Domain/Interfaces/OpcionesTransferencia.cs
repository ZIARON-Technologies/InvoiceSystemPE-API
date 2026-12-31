namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Configuración de recepción de vouchers de transferencia.</summary>
public sealed class OpcionesTransferencia
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Transferencia";

    /// <summary>Indica si se reciben vouchers.</summary>
    public bool Habilitado { get; set; }

    /// <summary>Tamaño máximo del formulario completo en bytes, incluyendo los campos y encabezados multipart.</summary>
    public int MaxBytesSolicitudVoucher { get; set; }

    /// <summary>Tamaño máximo permitido en bytes.</summary>
    public int MaxBytesVoucher { get; set; }
}