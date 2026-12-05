namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Registro de tarjeta tokenizada por cuenta; nunca contiene PAN, CVV ni token temporal.</summary>
public sealed class TarjetaPago : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la tarjeta.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Clave elegida por el cliente para evitar registros duplicados.</summary>
    public Guid ClaveIdempotencia { get; set; }

    /// <summary>Propietario que aceptó guardar la referencia.</summary>
    public Guid AceptadoPor { get; set; }

    /// <summary>Instante UTC de aceptación.</summary>
    public DateTime AceptadoEl { get; set; }

    /// <summary>Versión de las condiciones mostradas al titular.</summary>
    public string VersionCondiciones { get; set; }

    /// <summary>Texto íntegro de las condiciones aceptadas.</summary>
    public byte[] TextoCondicionesUtf8 { get; set; }

    /// <summary>Huella SHA-256 del texto aceptado.</summary>
    public string HuellaCondiciones { get; set; }

    /// <summary>Dirección publicada al aceptar las condiciones.</summary>
    public string UrlCondiciones { get; set; }

    /// <summary>Etapa del registro y conciliación.</summary>
    public EstadoTarjetaPago Estado { get; set; }

    /// <summary>Referencia de cliente cifrada mediante el protector de datos de la aplicación.</summary>
    public string ClienteProtegido { get; set; }

    /// <summary>Referencia de tarjeta cifrada mediante el protector de datos de la aplicación.</summary>
    public string TarjetaProtegida { get; set; }

    /// <summary>Marca visible para el titular.</summary>
    public string Marca { get; set; }

    /// <summary>Últimos cuatro dígitos visibles, nunca el número completo.</summary>
    public string UltimosCuatro { get; set; }

    /// <summary>Fecha UTC en que se retiró la tarjeta, si corresponde.</summary>
    public DateTime? RetiradaEl { get; set; }

    /// <summary>Instante UTC en que se reservó la única solicitud de eliminación en la pasarela.</summary>
    public DateTime? EliminacionSolicitadaEl { get; set; }

    /// <summary>Instante UTC en que el proveedor confirmó la eliminación.</summary>
    public DateTime? EliminacionConfirmadaEl { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }
}