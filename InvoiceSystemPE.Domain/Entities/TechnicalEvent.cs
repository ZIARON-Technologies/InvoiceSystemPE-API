namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Evento técnico (fallo, lentitud o error del navegador), separado de la auditoría de negocio. Solo se inserta, en
/// segundo plano y con límites: un pico de errores no debe saturar la base. Nunca lleva cuerpos ni cabeceras de las
/// solicitudes, tokens, secretos ni datos de tarjeta.
/// </summary>
public class TechnicalEvent
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Fecha y hora UTC del evento.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Dónde ocurrió: api, worker o navegador.
    /// </summary>
    public string Source { get; set; }

    /// <summary>
    /// Qué pasó (error no controlado, tiempo agotado, solicitud lenta, trabajo fallido, error del navegador).
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Ruta como plantilla (por ejemplo <c>api/comprobantes/{publicId}</c>), nombre del trabajo o ruta del navegador.
    /// </summary>
    public string Path { get; set; }

    /// <summary>
    /// Método HTTP, si aplica.
    /// </summary>
    public string Method { get; set; }

    /// <summary>
    /// Código HTTP de la respuesta, si aplica.
    /// </summary>
    public int? Code { get; set; }

    /// <summary>
    /// Duración en milisegundos, si aplica.
    /// </summary>
    public int? DurationMs { get; set; }

    /// <summary>
    /// Descripción breve y sin datos sensibles (por ejemplo, el tipo de la excepción).
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Detalle técnico acotado y depurado (por ejemplo, la pila del error del navegador).
    /// </summary>
    public string Detail { get; set; }

    /// <summary>
    /// Identificador de seguimiento de la solicitud o del ciclo.
    /// </summary>
    public string Correlation { get; set; }

    /// <summary>
    /// Usuario autenticado (identificador público, tomado del token, nunca del cuerpo).
    /// </summary>
    public Guid? UserPublicId { get; set; }

    /// <summary>
    /// Empresa activa del token, si la hay.
    /// </summary>
    public Guid? CompanyPublicId { get; set; }
}