namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro de clientes y tarjetas tokenizadas en una pasarela de pruebas.</summary>
public interface IPasarelaTarjetas
{
    /// <summary>Indica si la integración de tarjetas de prueba está habilitada y configurada.</summary>
    bool Disponible();

    /// <summary>Crea un cliente en la pasarela; una respuesta ambigua requiere conciliación.</summary>
    Task<string> CrearClienteAsync(DatosClientePasarela datos, CancellationToken cancellationToken = default);

    /// <summary>Asocia un token efímero a un cliente; no acepta datos completos de tarjeta.</summary>
    Task<TarjetaPasarela> CrearTarjetaAsync(string clienteId, string tokenTemporal, CancellationToken cancellationToken = default);

    /// <summary>Solicita al proveedor eliminar una tarjeta de prueba; un fallo puede ser ambiguo.</summary>
    Task EliminarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Consulta una tarjeta de prueba para comprobar su titularidad y estado en la pasarela.</summary>
    Task<TarjetaPasarela> ConsultarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default);
}