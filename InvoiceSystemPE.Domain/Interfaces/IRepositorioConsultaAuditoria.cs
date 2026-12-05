using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Trazabilidad;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consultas administrativas de solo lectura sobre la auditoría y los eventos técnicos (sin el filtro por empresa activa).</summary>
public interface IRepositorioConsultaAuditoria
{
    /// <summary>Registros de auditoría, del más reciente al más antiguo.</summary>
    /// <param name="filtro">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<PaginaConsulta<RegistroAuditoriaConsulta>> ListarAuditoriaAsync(FiltroAuditoria filtro, CancellationToken cancellationToken = default);

    /// <summary>Eventos técnicos, del más reciente al más antiguo.</summary>
    /// <param name="filtro">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    Task<PaginaConsulta<EventoTecnico>> ListarEventosAsync(FiltroEventosTecnicos filtro, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de una cuenta por su identificador público.</summary>
    /// <param name="idPublico">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> CuentaIdAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de una empresa por su identificador público.</summary>
    /// <param name="idPublico">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> EmpresaIdAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Identificador interno de un usuario por su identificador público.</summary>
    /// <param name="idPublico">Identificador público.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El identificador, o null si no existe.</returns>
    Task<int?> UsuarioIdAsync(Guid idPublico, CancellationToken cancellationToken = default);
}