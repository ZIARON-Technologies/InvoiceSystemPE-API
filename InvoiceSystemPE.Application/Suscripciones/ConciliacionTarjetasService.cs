using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Comprueba una tarjeta de prueba con el proveedor antes de asociarla a una cuenta.</summary>
public sealed class ConciliacionTarjetasService(IRepositorioUsuarios usuarios, IRepositorioTarjetasPago tarjetas, IRegistroAuditoria auditoria, IPasarelaTarjetas pasarela, IProtectorReferenciasTarjeta protector, TimeProvider reloj)
{
    /// <summary>Consulta una eliminación pendiente sin deducir la eliminación de una tarjeta inactiva o no encontrada.</summary>
    public async Task<Resultado<EstadoEliminacionTarjeta>> ConsultarEliminacionAsync(Guid operadorId, Guid tarjetaId, string motivo, CancellationToken cancellationToken = default)
    {
        motivo = motivo?.Trim();
        if (tarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return Resultado<EstadoEliminacionTarjeta>.Invalido("motivo", "Indica la tarjeta y el motivo de revisión.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<EstadoEliminacionTarjeta>.Prohibido("El operador no está disponible.");
        }

        var tarjeta = await tarjetas.ObtenerEliminacionPendienteAsync(tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return Resultado<EstadoEliminacionTarjeta>.NoEncontrado("No encontramos una eliminación pendiente de revisión.");
        }

        if (!pasarela.Disponible())
        {
            return Resultado<EstadoEliminacionTarjeta>.Conflicto("La pasarela de prueba no está disponible.");
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = tarjeta.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.tarjetas.consultar-eliminacion", Entidad = nameof(TarjetaPago), EntidadId = tarjetaId.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var referencia = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, false, tarjeta.TarjetaProtegida);
            var cliente = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, true, tarjeta.ClienteProtegido);
            var consultada = await pasarela.ConsultarTarjetaAsync(referencia, cancellationToken);
            if (consultada is null || consultada.Id != referencia || consultada.ClienteId != cliente)
            {
                return Resultado<EstadoEliminacionTarjeta>.Conflicto("La tarjeta no coincide con el cliente de la cuenta.");
            }

            return Resultado<EstadoEliminacionTarjeta>.Ok(new EstadoEliminacionTarjeta(consultada.Activa, reloj.GetUtcNow().UtcDateTime));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return Resultado<EstadoEliminacionTarjeta>.Conflicto("No se pudo verificar el estado con el proveedor; la eliminación permanece pendiente.");
        }
    }

    /// <summary>Consulta la tarjeta y solo concilia cuando pertenece al cliente cifrado original.</summary>
    public async Task<Resultado<bool>> ConciliarRegistroAsync(Guid operadorId, Guid tarjetaId, SolicitudConciliacionTarjeta solicitud, CancellationToken cancellationToken = default)
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        if (tarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500 || referencia?.StartsWith("crd_test_", StringComparison.Ordinal) != true || referencia.Length <= 9 || referencia.Length > 100 || referencia.Any(x => !char.IsAsciiLetterOrDigit(x) && x != '_'))
        {
            return Resultado<bool>.Invalido("solicitud", "Indica una referencia de prueba y el motivo de revisión.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        var tarjeta = await tarjetas.ObtenerPendienteAsync(tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return Resultado<bool>.NoEncontrado("No encontramos un registro de tarjeta conciliable.");
        }

        if (!pasarela.Disponible())
        {
            return Resultado<bool>.Conflicto("La pasarela de prueba no está disponible.");
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = tarjeta.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.tarjetas.consultar-proveedor", Entidad = nameof(TarjetaPago), EntidadId = tarjetaId.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var cliente = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, true, tarjeta.ClienteProtegido);
            var consultada = await pasarela.ConsultarTarjetaAsync(referencia, cancellationToken);
            if (consultada is null || !consultada.Activa || consultada.Id != referencia || consultada.ClienteId != cliente || string.IsNullOrWhiteSpace(consultada.Marca) || consultada.Marca.Length > 40 || consultada.UltimosCuatro?.Length != 4 || !consultada.UltimosCuatro.All(char.IsAsciiDigit))
            {
                return Resultado<bool>.Conflicto("La tarjeta no coincide con el cliente de la cuenta o sus datos son inválidos.");
            }

            var protegida = protector.Proteger(tarjeta.CuentaId, tarjeta.IdPublico, false, consultada.Id);
            var conciliada = await tarjetas.ConciliarRegistroAsync(tarjetaId, tarjeta.ClienteProtegido, protegida, consultada.Marca, consultada.UltimosCuatro, operador.Id, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
            return conciliada ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("El registro cambió durante la revisión.");
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return Resultado<bool>.Conflicto("No se pudo verificar la tarjeta con el proveedor.");
        }
    }
}