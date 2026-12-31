using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra el catálogo financiero sin modificar códigos históricos.</summary>
public sealed class EntidadesFinancierasService(IRepositorioEntidadesFinancieras entidades, IRepositorioUsuarios usuarios, TimeProvider reloj) : IEntidadesFinancierasService
{
    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EntidadFinancieraDetalle>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var lista = await entidades.ListarAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<EntidadFinancieraDetalle>>.Ok([.. lista.Select(x => new EntidadFinancieraDetalle(x.IdPublico, x.Codigo, x.Nombre, x.Activa))], AppResponseMessages.EndpointOperations.PlataformaEntidadesFinancierasListar, AppResponseCodes.Messages.EndpointOperations.PlataformaEntidadesFinancierasListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EntidadFinancieraDetalle>> CrearAsync(Guid operadorId, SolicitudEntidadFinanciera solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim().ToUpperInvariant();
        var nombre = solicitud?.Nombre?.Trim();
        if (string.IsNullOrEmpty(codigo) || codigo.Length > 50 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || !NombreValido(nombre))
        {
            return ApiResponse<EntidadFinancieraDetalle>.Invalid("entidad", AppResponseMessages.BusinessErrors.Validation094, AppResponseCodes.Messages.BusinessErrors.Validation094);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<EntidadFinancieraDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var existentes = await entidades.ListarAsync(cancellationToken);
        if (existentes.Any(x => string.Equals(x.Codigo, codigo, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return ApiResponse<EntidadFinancieraDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict100, AppResponseCodes.Messages.BusinessErrors.Conflict100);
        }

        var entidad = new EntidadFinanciera { Codigo = codigo, Nombre = nombre };
        var audit = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.entidades.crear", Entidad = nameof(EntidadFinanciera), EntidadId = entidad.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await entidades.CrearAsync(entidad, audit, cancellationToken))
        {
            return ApiResponse<EntidadFinancieraDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict101, AppResponseCodes.Messages.BusinessErrors.Conflict101);
        }

        return ApiResponse<EntidadFinancieraDetalle>.Ok(new EntidadFinancieraDetalle(entidad.IdPublico, entidad.Codigo, entidad.Nombre, entidad.Activa), AppResponseMessages.EndpointOperations.PlataformaEntidadesFinancierasCrear, AppResponseCodes.Messages.EndpointOperations.PlataformaEntidadesFinancierasCrear);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ActualizarAsync(Guid operadorId, Guid idPublico, ActualizacionEntidadFinanciera solicitud, CancellationToken cancellationToken = default)
    {
        var nombre = solicitud?.Nombre?.Trim();
        if (idPublico == Guid.Empty || !NombreValido(nombre) || solicitud.Activa is null)
        {
            return ApiResponse<bool>.Invalid("nombre", AppResponseMessages.BusinessErrors.Validation095, AppResponseCodes.Messages.BusinessErrors.Validation095);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var existentes = await entidades.ListarAsync(cancellationToken);
        if (!existentes.Any(x => x.IdPublico == idPublico))
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound031, AppResponseCodes.Messages.BusinessErrors.NotFound031);
        }

        if (existentes.Any(x => x.IdPublico != idPublico && string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict102, AppResponseCodes.Messages.BusinessErrors.Conflict102);
        }

        var audit = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.entidades.actualizar", Entidad = nameof(EntidadFinanciera), EntidadId = idPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        var actualizado = await entidades.ActualizarAsync(idPublico, nombre, solicitud.Activa.Value, audit, cancellationToken);

        return actualizado ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaEntidadesFinancierasActualizar, AppResponseCodes.Messages.EndpointOperations.PlataformaEntidadesFinancierasActualizar) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict103, AppResponseCodes.Messages.BusinessErrors.Conflict103);
    }

    private static bool NombreValido(string nombre)
    {
        return !string.IsNullOrWhiteSpace(nombre) && nombre.Length <= 150 && !nombre.Any(char.IsControl);
    }
}