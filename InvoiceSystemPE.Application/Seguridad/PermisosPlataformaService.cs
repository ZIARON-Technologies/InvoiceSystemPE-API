using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Aplica validaciones antes de modificar asignaciones de plataforma.</summary>
public sealed class PermisosPlataformaService(IRepositorioPermisosPlataforma permisos, TimeProvider reloj) : IPermisosPlataformaService
{
    private static readonly HashSet<string> CodigosPermitidos =
    [
        with(StringComparer.Ordinal),
        PermisosPlataforma.PagosConsultar,
        PermisosPlataforma.PagosResolver,
        PermisosPlataforma.PagosConfigurar,
        PermisosPlataforma.PermisosAdministrar,
        PermisosPlataforma.AuditoriaConsultar
    ];

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<string>>> ListarAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var resultado = await permisos.ListarVigentesAsync(usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<string>>.Ok(resultado, AppResponseMessages.EndpointOperations.PlataformaPermisosListar, AppResponseCodes.Messages.EndpointOperations.PlataformaPermisosListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UsuarioPermisosPlataforma>> BuscarAsync(Guid actorId, SolicitudBusquedaUsuarioPlataforma solicitud, CancellationToken cancellationToken = default)
    {
        var correo = ReglasCuenta.NormalizarCorreo(solicitud?.Correo);
        var arroba = correo.IndexOf('@');
        if (actorId == Guid.Empty || correo.Length > 254 || arroba < 1 || arroba == correo.Length - 1 || correo.Any(char.IsWhiteSpace))
        {
            return ApiResponse<UsuarioPermisosPlataforma>.Invalid("correo", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var usuario = await permisos.BuscarPorCorreoAsync(actorId, correo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return usuario is null
            ? ApiResponse<UsuarioPermisosPlataforma>.NotFound(AppResponseMessages.BusinessErrors.NotFound041, AppResponseCodes.Messages.BusinessErrors.NotFound041)
            : ApiResponse<UsuarioPermisosPlataforma>.Ok(usuario, AppResponseMessages.EndpointOperations.PlataformaPermisosBuscar, AppResponseCodes.Messages.EndpointOperations.PlataformaPermisosBuscar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<UsuarioPermisosPlataforma>>> ListarAsignadosAsync(CancellationToken cancellationToken = default)
    {
        var asignados = await permisos.ListarAsignadosAsync(reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<UsuarioPermisosPlataforma>>.Ok(asignados, AppResponseMessages.EndpointOperations.PlataformaPermisosListarAsignados, AppResponseCodes.Messages.EndpointOperations.PlataformaPermisosListarAsignados);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<string>>> ListarPropiosAsync(Guid? usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> resultado = usuarioIdPublico is null ? [] : await permisos.ListarVigentesAsync(usuarioIdPublico.Value, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<string>>.Ok(resultado, AppResponseMessages.EndpointOperations.PlataformaAccesoListar, AppResponseCodes.Messages.EndpointOperations.PlataformaAccesoListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, CancellationToken cancellationToken = default)
    {
        ticket = ticket?.Trim();
        operador = operador?.Trim();
        if (usuarioIdPublico == Guid.Empty || !TextoValido(ticket, 80) || !TextoValido(operador, 100))
        {
            return ApiResponse<bool>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation066, AppResponseCodes.Messages.BusinessErrors.Validation066);
        }

        var creado = await permisos.InicializarAsync(usuarioIdPublico, ticket, operador, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return creado ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict024, AppResponseCodes.Messages.BusinessErrors.Conflict024);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> CambiarAsync(Guid actorId, Guid usuarioIdPublico, SolicitudPermisoPlataforma solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (actorId == Guid.Empty || usuarioIdPublico == Guid.Empty || actorId == usuarioIdPublico || solicitud?.Activo is null || !CodigosPermitidos.Contains(codigo ?? string.Empty)
            || !TextoValido(motivo, 500) || solicitud.ExpiraEl is { Kind: not DateTimeKind.Utc } || solicitud.Activo == true && solicitud.ExpiraEl <= ahora)
        {
            return ApiResponse<bool>.Invalid("permiso", AppResponseMessages.BusinessErrors.Validation067, AppResponseCodes.Messages.BusinessErrors.Validation067);
        }

        var actualizado = await permisos.CambiarAsync(actorId, usuarioIdPublico, codigo, solicitud.Activo.Value, solicitud.ExpiraEl, motivo, ahora, cancellationToken);
        return actualizado ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPermisosCambiar, AppResponseCodes.Messages.EndpointOperations.PlataformaPermisosCambiar) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict025, AppResponseCodes.Messages.BusinessErrors.Conflict025);
    }

    private static bool TextoValido(string texto, int maximo)
    {
        return !string.IsNullOrWhiteSpace(texto) && texto.Length <= maximo && !texto.Any(char.IsControl);
    }
}