using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra el catálogo financiero sin modificar códigos históricos.</summary>
public sealed class EntidadesFinancierasService(IRepositorioEntidadesFinancieras entidades, IRepositorioUsuarios usuarios, TimeProvider reloj) : IEntidadesFinancierasService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EntidadFinancieraDetalle>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var lista = await entidades.ListarAsync(cancellationToken);
        return [.. lista.Select(x => new EntidadFinancieraDetalle(x.IdPublico, x.Codigo, x.Nombre, x.Activa))];
    }

    /// <inheritdoc />
    public async Task<Resultado<EntidadFinancieraDetalle>> CrearAsync(Guid operadorId, SolicitudEntidadFinanciera solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim().ToUpperInvariant();
        var nombre = solicitud?.Nombre?.Trim();
        if (string.IsNullOrEmpty(codigo) || codigo.Length > 50 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || !NombreValido(nombre))
        {
            return Resultado<EntidadFinancieraDetalle>.Invalido("entidad", "Indica un código y nombre válidos para la entidad financiera.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<EntidadFinancieraDetalle>.Prohibido("El operador no está disponible.");
        }

        var existentes = await entidades.ListarAsync(cancellationToken);
        if (existentes.Any(x => string.Equals(x.Codigo, codigo, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return Resultado<EntidadFinancieraDetalle>.Conflicto("Ya existe una entidad con ese código o nombre.");
        }

        var entidad = new EntidadFinanciera { Codigo = codigo, Nombre = nombre };
        var audit = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.entidades.crear", Entidad = nameof(EntidadFinanciera), EntidadId = entidad.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await entidades.CrearAsync(entidad, audit, cancellationToken))
        {
            return Resultado<EntidadFinancieraDetalle>.Conflicto("No se pudo crear la entidad. Verifica que el permiso siga vigente y que el código y nombre no estén en uso.");
        }

        return Resultado<EntidadFinancieraDetalle>.Ok(new EntidadFinancieraDetalle(entidad.IdPublico, entidad.Codigo, entidad.Nombre, entidad.Activa));
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ActualizarAsync(Guid operadorId, Guid idPublico, ActualizacionEntidadFinanciera solicitud, CancellationToken cancellationToken = default)
    {
        var nombre = solicitud?.Nombre?.Trim();
        if (idPublico == Guid.Empty || !NombreValido(nombre) || solicitud.Activa is null)
        {
            return Resultado<bool>.Invalido("nombre", "Indica un nombre válido para la entidad financiera.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        var existentes = await entidades.ListarAsync(cancellationToken);
        if (!existentes.Any(x => x.IdPublico == idPublico))
        {
            return Resultado<bool>.NoEncontrado("No encontramos la entidad financiera.");
        }

        if (existentes.Any(x => x.IdPublico != idPublico && string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return Resultado<bool>.Conflicto("Ya existe una entidad con ese nombre.");
        }

        var audit = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.entidades.actualizar", Entidad = nameof(EntidadFinanciera), EntidadId = idPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        var actualizado = await entidades.ActualizarAsync(idPublico, nombre, solicitud.Activa.Value, audit, cancellationToken);

        return actualizado ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("No se pudo actualizar la entidad. Verifica que el permiso siga vigente y que el nombre no esté en uso.");
    }

    private static bool NombreValido(string nombre)
    {
        return !string.IsNullOrWhiteSpace(nombre) && nombre.Length <= 150 && !nombre.Any(char.IsControl);
    }
}