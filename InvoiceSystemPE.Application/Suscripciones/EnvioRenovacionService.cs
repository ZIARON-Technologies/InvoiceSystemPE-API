using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Envía un único intento recurrente de prueba y verifica el cargo con el proveedor.</summary>
public sealed class EnvioRenovacionService(IRepositorioReservasRenovacion reservas, IRepositorioIntentosPago intentos, IProtectorReferenciasTarjeta protector, IPasarelaCargosRecurrentes pasarela, ICargosTokenizadosService cargos, OpcionesTarjetasPago opciones, TimeProvider reloj) : IEnvioRenovacionService
{
    /// <summary>Intenta enviar una reserva una sola vez; falso indica que no quedó un pago verificado.</summary>
    public async Task<ApiResponse<bool>> EnviarAsync(Guid reservaId, CancellationToken cancellationToken = default)
    {
        if (reservaId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("reserva", AppResponseMessages.BusinessErrors.Validation096, AppResponseCodes.Messages.BusinessErrors.Validation096);
        }

        if (!opciones.RenovacionPublicada() || !pasarela.Disponible())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict104, AppResponseCodes.Messages.BusinessErrors.Conflict104);
        }

        var envio = await reservas.TomarParaEnvioAsync(reservaId, opciones.VersionCondicionesRenovacion, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        if (envio is null)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict105, AppResponseCodes.Messages.BusinessErrors.Conflict105);
        }

        CargoPasarela cargo = null;
        try
        {
            var tarjeta = protector.Desproteger(envio.CuentaId, envio.TarjetaId, false, envio.TarjetaProtegida);
            var respuesta = await pasarela.CrearAsync(new SolicitudCargoRecurrentePasarela(envio.OrdenId, envio.Importe, envio.Correo, tarjeta), cancellationToken);
            if (respuesta is not null && respuesta.Id?.StartsWith("chr_test_", StringComparison.Ordinal) == true && respuesta.Id.Length <= 100
                && respuesta.Id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') && respuesta.OrdenId == envio.OrdenId
                && respuesta.Moneda == "PEN" && respuesta.Centimos == checked((long)(envio.Importe * 100)))
            {
                cargo = respuesta;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException or System.Security.Cryptography.CryptographicException)
        {
            // Una respuesta ausente puede corresponder a un cargo recibido: no se vuelve a enviar.
        }

        var intento = await intentos.FinalizarPreparacionAsync(envio.IntentoId, cargo?.Id, CancellationToken.None);
        if (cargo is null || intento.ReferenciaProveedor != cargo.Id || !cargo.Capturado || !cargo.Pagado || cargo.EnDisputa || cargo.CentimosDevueltos != 0 || cargo.CentimosActuales != cargo.Centimos)
        {
            return ApiResponse<bool>.Ok(false);
        }

        var verificado = await cargos.ProcesarCargoConsultadoAsync(cargo, CancellationToken.None);
        return ApiResponse<bool>.Ok(verificado.Status && verificado.Value);
    }
}