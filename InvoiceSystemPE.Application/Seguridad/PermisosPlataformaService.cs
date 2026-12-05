using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Aplica validaciones antes de modificar asignaciones de plataforma.</summary>
public sealed class PermisosPlataformaService(IRepositorioPermisosPlataforma permisos, TimeProvider reloj) : IPermisosPlataformaService
{
    private static readonly HashSet<string> CodigosPermitidos = new(StringComparer.Ordinal)
    {
        PermisosPlataforma.PagosConsultar,
        PermisosPlataforma.PagosResolver,
        PermisosPlataforma.PagosConfigurar,
        PermisosPlataforma.PermisosAdministrar,
        PermisosPlataforma.AuditoriaConsultar
    };

    /// <inheritdoc />
    public async Task<Resultado<bool>> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, CancellationToken cancellationToken = default)
    {
        ticket = ticket?.Trim();
        operador = operador?.Trim();
        if (usuarioIdPublico == Guid.Empty || !TextoValido(ticket, 80) || !TextoValido(operador, 100))
        {
            return Resultado<bool>.Invalido("solicitud", "Indica usuario, ticket y operador de soporte válidos.");
        }

        var creado = await permisos.InicializarAsync(usuarioIdPublico, ticket, operador, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return creado ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("Ya se inicializó la plataforma o el usuario no está activo con MFA.");
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> CambiarAsync(Guid actorId, Guid usuarioIdPublico, SolicitudPermisoPlataforma solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (actorId == Guid.Empty || usuarioIdPublico == Guid.Empty || actorId == usuarioIdPublico || solicitud?.Activo is null || !CodigosPermitidos.Contains(codigo ?? string.Empty)
            || !TextoValido(motivo, 500) || solicitud.ExpiraEl is { Kind: not DateTimeKind.Utc } || solicitud.Activo == true && solicitud.ExpiraEl <= ahora)
        {
            return Resultado<bool>.Invalido("permiso", "Indica otro usuario, un permiso permitido, motivo y vencimiento UTC futuro si corresponde.");
        }

        var actualizado = await permisos.CambiarAsync(actorId, usuarioIdPublico, codigo, solicitud.Activo.Value, solicitud.ExpiraEl, motivo, ahora, cancellationToken);
        return actualizado ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("No se pudo modificar el permiso. Verifica la autorización y el estado del usuario.");
    }

    private static bool TextoValido(string texto, int maximo)
    {
        return !string.IsNullOrWhiteSpace(texto) && texto.Length <= maximo && !texto.Any(char.IsControl);
    }
}