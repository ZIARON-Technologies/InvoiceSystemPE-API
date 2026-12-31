namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Evento técnico (fallo, lentitud o error del navegador), separado de la auditoría de negocio. Solo se inserta, en
/// segundo plano y con límites: un pico de errores no debe saturar la base. Nunca lleva cuerpos ni cabeceras de las
/// solicitudes, tokens, secretos ni datos de tarjeta.
/// </summary>
public class EventoTecnico
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Fecha y hora UTC del evento.
    /// </summary>
    public DateTime Fecha { get; set; }

    /// <summary>
    /// Dónde ocurrió: api, worker o navegador.
    /// </summary>
    public string Origen { get; set; }

    /// <summary>
    /// Qué pasó (error no controlado, tiempo agotado, solicitud lenta, trabajo fallido, error del navegador).
    /// </summary>
    public string Tipo { get; set; }

    /// <summary>
    /// Ruta como plantilla (por ejemplo <c>api/comprobantes/{idPublico}</c>), nombre del trabajo o ruta del navegador.
    /// </summary>
    public string Ruta { get; set; }

    /// <summary>
    /// Método HTTP, si aplica.
    /// </summary>
    public string Metodo { get; set; }

    /// <summary>
    /// Código HTTP de la respuesta, si aplica.
    /// </summary>
    public int? Codigo { get; set; }

    /// <summary>
    /// Duración en milisegundos, si aplica.
    /// </summary>
    public int? DuracionMs { get; set; }

    /// <summary>
    /// Descripción breve y sin datos sensibles (por ejemplo, el tipo de la excepción).
    /// </summary>
    public string Mensaje { get; set; }

    /// <summary>
    /// Detalle técnico acotado y depurado (por ejemplo, la pila del error del navegador).
    /// </summary>
    public string Detalle { get; set; }

    /// <summary>
    /// Identificador de seguimiento de la solicitud o del ciclo.
    /// </summary>
    public string Correlacion { get; set; }

    /// <summary>
    /// Usuario autenticado (identificador público, tomado del token, nunca del cuerpo).
    /// </summary>
    public Guid? UsuarioIdPublico { get; set; }

    /// <summary>
    /// Empresa activa del token, si la hay.
    /// </summary>
    public Guid? EmpresaIdPublico { get; set; }
}