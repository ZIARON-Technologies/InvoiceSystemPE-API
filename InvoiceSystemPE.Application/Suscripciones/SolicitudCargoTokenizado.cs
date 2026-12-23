using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Token temporal y condiciones aceptadas para solicitar un cargo de prueba.</summary>
public sealed class SolicitudCargoTokenizado
{
    /// <summary>Token temporal generado por el proveedor; no se guarda ni se registra.</summary>
    public string Token { get; set; }

    /// <summary>
    /// Identificador del dispositivo generado por Culqi3DS en el navegador (opcional; letras, números y guiones, hasta 100).
    /// No identifica a la persona y no confirma ningún pago.
    /// </summary>
    public string DispositivoId { get; set; }

    /// <summary>Confirmación expresa del propietario.</summary>
    public bool AceptaCondiciones { get; set; }

    /// <summary>Condiciones comerciales que se muestran al propietario.</summary>
    public CondicionesCheckout Condiciones { get; set; }

    /// <summary>Representación sin información sensible.</summary>
    public override string ToString()
    {
        return AppResponseMessages.ProtectedDescriptions.TokenizedRequest;
    }
}