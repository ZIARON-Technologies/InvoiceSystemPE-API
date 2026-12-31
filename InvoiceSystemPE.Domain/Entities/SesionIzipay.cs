namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Identificadores públicos de una sesión de pago Izipay; no almacena el token de sesión.</summary>
public sealed class SesionIzipay : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Intento de pago al que pertenece la sesión.</summary>
    public long IntentoPagoId { get; set; }

    /// <summary>Identificador de correlación generado por la plataforma.</summary>
    public string Transaccion { get; set; }

    /// <summary>Número de orden enviado a la pasarela.</summary>
    public string NumeroOrden { get; set; }

    /// <summary>Instante límite de la sesión en UTC.</summary>
    public DateTime ExpiraEl { get; set; }

    /// <summary>Intento de pago asociado.</summary>
    public IntentoPago IntentoPago { get; set; }
}