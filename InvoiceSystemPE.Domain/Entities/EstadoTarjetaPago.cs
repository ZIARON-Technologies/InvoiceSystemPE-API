namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Etapa de registro de una tarjeta tokenizada; no indica que exista un pago.</summary>
public enum EstadoTarjetaPago : byte
{
    /// <summary>Reserva previa al contacto con el proveedor.</summary>
    Preparando = 1,

    /// <summary>Referencia tokenizada confirmada por el proveedor.</summary>
    Activa = 2,

    /// <summary>Respuesta ambigua que exige conciliación antes de reintentar.</summary>
    ResultadoDesconocido = 3,

    /// <summary>Tarjeta retirada; no debe utilizarse para nuevos cobros.</summary>
    Retirada = 4
}