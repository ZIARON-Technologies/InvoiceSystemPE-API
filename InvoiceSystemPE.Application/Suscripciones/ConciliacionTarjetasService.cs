using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Comprueba una tarjeta de prueba con el proveedor antes de asociarla a una cuenta.</summary>
public sealed class ConciliacionTarjetasService(IRepositorioUsuarios usuarios, IRepositorioTarjetasPago tarjetas, IRegistroAuditoria auditoria, IPasarelaTarjetas pasarela, IProtectorReferenciasTarjeta protector, TimeProvider reloj) : IConciliacionTarjetasService
{
    /// <summary>Consulta una eliminación pendiente sin deducir la eliminación de una tarjeta inactiva o no encontrada.</summary>
    public async Task<ApiResponse<EstadoEliminacionTarjeta>> ConsultarEliminacionAsync(Guid operadorId, Guid tarjetaId, string motivo, CancellationToken cancellationToken = default)
    {
        motivo = motivo?.Trim();
        if (tarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<EstadoEliminacionTarjeta>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation081, AppResponseCodes.Messages.BusinessErrors.Validation081);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<EstadoEliminacionTarjeta>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var tarjeta = await tarjetas.ObtenerEliminacionPendienteAsync(tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return ApiResponse<EstadoEliminacionTarjeta>.NotFound(AppResponseMessages.BusinessErrors.NotFound025, AppResponseCodes.Messages.BusinessErrors.NotFound025);
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<EstadoEliminacionTarjeta>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = tarjeta.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.tarjetas.consultar-eliminacion", Entidad = nameof(TarjetaPago), EntidadId = tarjetaId.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var referencia = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, false, tarjeta.TarjetaProtegida);
            var cliente = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, true, tarjeta.ClienteProtegido);
            var consultada = await pasarela.ConsultarTarjetaAsync(referencia, cancellationToken);
            if (consultada is null || consultada.Id != referencia || consultada.ClienteId != cliente)
            {
                return ApiResponse<EstadoEliminacionTarjeta>.Conflict(AppResponseMessages.BusinessErrors.Conflict083, AppResponseCodes.Messages.BusinessErrors.Conflict083);
            }

            return ApiResponse<EstadoEliminacionTarjeta>.Ok(new EstadoEliminacionTarjeta(consultada.Activa, reloj.GetUtcNow().UtcDateTime), AppResponseMessages.EndpointOperations.PlataformaPanelConsultarEliminacionTarjeta, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelConsultarEliminacionTarjeta);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<EstadoEliminacionTarjeta>.Conflict(AppResponseMessages.BusinessErrors.Conflict084, AppResponseCodes.Messages.BusinessErrors.Conflict084);
        }
    }

    /// <summary>Consulta la tarjeta y solo concilia cuando pertenece al cliente cifrado original.</summary>
    public async Task<ApiResponse<bool>> ConciliarRegistroAsync(Guid operadorId, Guid tarjetaId, SolicitudConciliacionTarjeta solicitud, CancellationToken cancellationToken = default)
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        if (tarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500 || referencia?.StartsWith("crd_test_", StringComparison.Ordinal) != true || referencia.Length <= 9 || referencia.Length > 100 || referencia.Any(x => !char.IsAsciiLetterOrDigit(x) && x != '_'))
        {
            return ApiResponse<bool>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation082, AppResponseCodes.Messages.BusinessErrors.Validation082);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var tarjeta = await tarjetas.ObtenerPendienteAsync(tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound026, AppResponseCodes.Messages.BusinessErrors.NotFound026);
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = tarjeta.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.tarjetas.consultar-proveedor", Entidad = nameof(TarjetaPago), EntidadId = tarjetaId.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var cliente = protector.Desproteger(tarjeta.CuentaId, tarjeta.IdPublico, true, tarjeta.ClienteProtegido);
            var consultada = await pasarela.ConsultarTarjetaAsync(referencia, cancellationToken);
            if (consultada is null || !consultada.Activa || consultada.Id != referencia || consultada.ClienteId != cliente || string.IsNullOrWhiteSpace(consultada.Marca) || consultada.Marca.Length > 40 || consultada.UltimosCuatro?.Length != 4 || !consultada.UltimosCuatro.All(char.IsAsciiDigit))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict085, AppResponseCodes.Messages.BusinessErrors.Conflict085);
            }

            var protegida = protector.Proteger(tarjeta.CuentaId, tarjeta.IdPublico, false, consultada.Id);
            var conciliada = await tarjetas.ConciliarRegistroAsync(tarjetaId, tarjeta.ClienteProtegido, protegida, consultada.Marca, consultada.UltimosCuatro, operador.Id, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
            return conciliada ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPanelConciliarTarjeta, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelConciliarTarjeta) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict086, AppResponseCodes.Messages.BusinessErrors.Conflict086);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict087, AppResponseCodes.Messages.BusinessErrors.Conflict087);
        }
    }
}