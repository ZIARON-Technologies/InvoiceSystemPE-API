using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de guías de remisión de la empresa activa.
/// </summary>
public interface IRepositorioGuiasRemision
{
    /// <summary>Busca guías paginadas de la empresa activa.</summary>
#pragma warning disable S107
    Task<(List<GuiaRemision> Items, int Total)> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Obtiene una guía con sus bienes trasladados.</summary>
    Task<GuiaRemision> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Guía de la empresa activa registrada con esa clave de idempotencia, o null.</summary>
    Task<GuiaRemision> ObtenerPorClaveAsync(string claveIdempotencia, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una guía con su empresa y credenciales para firmarla, enviarla o imprimirla. Respeta el filtro de empresa:
    /// en la API solo devuelve guías de la empresa activa; el Worker quita el filtro antes de procesar la cola.
    /// </summary>
    Task<GuiaRemision> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<List<Guid>> ListarPorEnviarAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default);

    /// <summary>Agrega una nueva guía.</summary>
    void Agregar(GuiaRemision guia);

    /// <summary>Guarda los cambios.</summary>
    Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}