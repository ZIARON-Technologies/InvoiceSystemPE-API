namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Progreso de la preparación de una orden externa; ninguno de estos estados confirma pago.</summary>
public enum EstadoIntentoPago : byte
{
    /// <summary>Reservado antes de contactar al proveedor; puede requerir conciliación si el proceso se interrumpe.</summary>
    Preparando = 1,

    /// <summary>El proveedor devolvió una orden compatible para continuar en checkout.</summary>
    Preparado = 2,

    /// <summary>No se pudo verificar la respuesta; no se debe repetir automáticamente.</summary>
    ResultadoDesconocido = 3,

    /// <summary>Intento recurrente guardado que todavía no ha sido tomado para envío.</summary>
    Reservado = 4,

    /// <summary>
    /// Cerrado por plataforma tras comprobar que no hubo cobro y vencido el plazo de gracia. Ya no bloquea nuevos pagos;
    /// si después llega un pago verificado, queda para revisión y no activa nada.
    /// </summary>
    CerradoSinPago = 5,

    /// <summary>
    /// El proveedor pidió autenticación 3DS y no creó el cargo, según la respuesta confirmada en configuración. Admite
    /// una sola continuación con el mismo token y dispositivo; cualquier otra respuesta deja el intento incierto.
    /// </summary>
    RequiereAutenticacion = 6
}