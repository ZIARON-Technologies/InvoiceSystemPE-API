namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Preparación de órdenes en una pasarela externa, sin procesar información de tarjeta.</summary>
public interface IPasarelaOrdenes
{
    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    bool Disponible();

    /// <summary>Clave pública de pruebas que necesita el checkout, sin exponer credenciales privadas.</summary>
    string ClavePublica();

    /// <summary>Crea una orden externa aún no pagada.</summary>
    Task<OrdenPasarela> CrearAsync(SolicitudOrdenPasarela solicitud, CancellationToken cancellationToken = default);

    /// <summary>Consulta el estado de una orden directamente en el proveedor.</summary>
    Task<OrdenPasarela> ConsultarAsync(string referencia, CancellationToken cancellationToken = default);
}