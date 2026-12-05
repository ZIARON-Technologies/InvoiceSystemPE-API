using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Condiciones expresas de renovación de una cuenta; no representa un cobro.</summary>
public sealed class AutorizacionRenovacion : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Tarjeta tokenizada elegida.</summary>
    public long TarjetaPagoId { get; set; }

    /// <summary>Período vigente o próximo al que se aplica la autorización; las reservas conservan el historial.</summary>
    public long PeriodoContratadoId { get; set; }

    /// <summary>Código del plan aceptado.</summary>
    public string CodigoPlan { get; set; }

    /// <summary>Frecuencia del plan aceptado.</summary>
    public CicloFacturacion Ciclo { get; set; }

    /// <summary>Importe máximo autorizado para un ciclo.</summary>
    public decimal ImporteMaximo { get; set; }

    /// <summary>Moneda del importe máximo.</summary>
    public string Moneda { get; set; }

    /// <summary>Versión de condiciones aceptadas.</summary>
    public string VersionCondiciones { get; set; }

    /// <summary>Texto íntegro aceptado, codificado en UTF-8.</summary>
    public byte[] TextoCondicionesUtf8 { get; set; }

    /// <summary>Huella SHA-256 del texto aceptado.</summary>
    public string HuellaCondiciones { get; set; }

    /// <summary>Dirección publicada al aceptar las condiciones.</summary>
    public string UrlCondiciones { get; set; }

    /// <summary>Propietario que otorgó la autorización.</summary>
    public Guid AceptadoPor { get; set; }

    /// <summary>Instante UTC de aceptación.</summary>
    public DateTime AceptadoEl { get; set; }

    /// <summary>Instante UTC de revocación, si existe.</summary>
    public DateTime? RevocadaEl { get; set; }

    /// <summary>Propietario que revocó la autorización.</summary>
    public Guid? RevocadaPor { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }

    /// <summary>Tarjeta seleccionada.</summary>
    public TarjetaPago TarjetaPago { get; set; }

    /// <summary>Período de referencia.</summary>
    public PeriodoContratado PeriodoContratado { get; set; }
}