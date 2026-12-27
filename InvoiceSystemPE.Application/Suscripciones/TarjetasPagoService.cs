using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra referencias tokenizadas de prueba sin conservar el token temporal.</summary>
public sealed class TarjetasPagoService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioTarjetasPago tarjetas, IPasarelaTarjetas pasarela, IProtectorReferenciasTarjeta protector, OpcionesTarjetasPago opciones, TimeProvider reloj) : ITarjetasPagoService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeSoloPropietario = AppResponseMessages.SharedErrors.PaymentCardOwnerRequired;

    /// <inheritdoc />
    public async Task<ApiResponse<CondicionesTarjetaPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken) is null)
        {
            return ApiResponse<CondicionesTarjetaPublicadas>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        if (!opciones.TarjetasPublicadas())
        {
            return ApiResponse<CondicionesTarjetaPublicadas>.Conflict(AppResponseMessages.BusinessErrors.Conflict163, AppResponseCodes.Messages.BusinessErrors.Conflict163);
        }

        return ApiResponse<CondicionesTarjetaPublicadas>.Ok(new CondicionesTarjetaPublicadas(opciones.VersionCondiciones, opciones.UrlCondiciones, pasarela.Disponible(), opciones.TextoCondiciones, opciones.HuellaCondiciones()), AppResponseMessages.EndpointOperations.TarjetasPagoCondiciones, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoCondiciones);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<TarjetaPagoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudTarjetaPago solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || !solicitud.AceptaCondiciones || string.IsNullOrWhiteSpace(solicitud.VersionCondiciones) || solicitud.VersionCondiciones.Length > 40)
        {
            return ApiResponse<TarjetaPagoDetalle>.Invalid("condiciones", AppResponseMessages.BusinessErrors.Validation126, AppResponseCodes.Messages.BusinessErrors.Validation126);
        }

        var token = solicitud.Token?.Trim();
        if (token is null || !token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.Length <= 9 || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<TarjetaPagoDetalle>.Invalid("token", AppResponseMessages.BusinessErrors.Validation127, AppResponseCodes.Messages.BusinessErrors.Validation127);
        }

        var contacto = solicitud.Contacto;
        if (contacto is null || new[] { contacto.Nombres, contacto.Apellidos, contacto.Correo, contacto.Direccion, contacto.Ciudad, contacto.CodigoPais, contacto.Telefono }.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 200))
        {
            return ApiResponse<TarjetaPagoDetalle>.Invalid("contacto", AppResponseMessages.BusinessErrors.Validation128, AppResponseCodes.Messages.BusinessErrors.Validation128);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<TarjetaPagoDetalle>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict164, AppResponseCodes.Messages.BusinessErrors.Conflict164);
        }

        if (!opciones.TarjetasPublicadas() || !string.Equals(solicitud.VersionCondiciones.Trim(), opciones.VersionCondiciones, StringComparison.Ordinal) || !string.Equals(solicitud.HuellaCondiciones, opciones.HuellaCondiciones(), StringComparison.Ordinal))
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict165, AppResponseCodes.Messages.BusinessErrors.Conflict165);
        }

        var nueva = new TarjetaPago { CuentaId = cuenta.Value, ClaveIdempotencia = solicitud.ClaveIdempotencia, AceptadoPor = usuarioId, AceptadoEl = reloj.GetUtcNow().UtcDateTime, VersionCondiciones = solicitud.VersionCondiciones.Trim(), TextoCondicionesUtf8 = Encoding.UTF8.GetBytes(opciones.TextoCondiciones), HuellaCondiciones = opciones.HuellaCondiciones(), UrlCondiciones = opciones.UrlCondiciones, Estado = EstadoTarjetaPago.Preparando };
        var (tarjeta, creada) = await tarjetas.ReservarAsync(nueva, cancellationToken);
        if (!creada)
        {
            if (tarjeta.AceptadoPor != usuarioId || tarjeta.VersionCondiciones != nueva.VersionCondiciones || tarjeta.HuellaCondiciones != nueva.HuellaCondiciones)
            {
                return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict166, AppResponseCodes.Messages.BusinessErrors.Conflict166);
            }

            return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(tarjeta), AppResponseMessages.EndpointOperations.TarjetasPagoRegistrar, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoRegistrar);
        }

        try
        {
            var cliente = await pasarela.CrearClienteAsync(contacto, cancellationToken);
            var clienteProtegido = protector.Proteger(cuenta.Value, nueva.IdPublico, true, cliente);
            if (!await tarjetas.GuardarClienteAsync(nueva.Id, clienteProtegido, CancellationToken.None))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message013);
            }

            var respuesta = await pasarela.CrearTarjetaAsync(cliente, token, cancellationToken);
            if (respuesta is null || respuesta.ClienteId != cliente || string.IsNullOrWhiteSpace(respuesta.Id) || string.IsNullOrWhiteSpace(respuesta.Marca) || respuesta.Marca.Length > 40 || respuesta.UltimosCuatro?.Length != 4 || !respuesta.UltimosCuatro.All(char.IsAsciiDigit))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message014);
            }

            var tarjetaProtegida = protector.Proteger(cuenta.Value, nueva.IdPublico, false, respuesta.Id);
            if (!await tarjetas.ActivarAsync(nueva.Id, tarjetaProtegida, respuesta.Marca, respuesta.UltimosCuatro, CancellationToken.None))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message013);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            // Una respuesta ambigua puede representar una operación recibida: nunca se reenvía el token.
            await tarjetas.MarcarDesconocidaAsync(nueva.Id, CancellationToken.None);
        }

        var actual = (await tarjetas.ListarAsync(cuenta.Value, CancellationToken.None)).Single(x => x.Id == nueva.Id);
        return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(actual), AppResponseMessages.EndpointOperations.TarjetasPagoRegistrar, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoRegistrar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TarjetaPagoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<IReadOnlyList<TarjetaPagoDetalle>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden056, AppResponseCodes.Messages.BusinessErrors.Forbidden056);
        }

        var lista = await tarjetas.ListarAsync(cuenta.Value, cancellationToken);
        return ApiResponse<IReadOnlyList<TarjetaPagoDetalle>>.Ok([.. lista.Select(Detalle)], AppResponseMessages.EndpointOperations.TarjetasPagoListar, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CondicionesTarjetaAceptadas>> AceptacionAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CondicionesTarjetaAceptadas>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden057, AppResponseCodes.Messages.BusinessErrors.Forbidden057);
        }

        var tarjeta = await tarjetas.ObtenerCondicionesAsync(cuenta.Value, tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return ApiResponse<CondicionesTarjetaAceptadas>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (tarjeta.TextoCondicionesUtf8 is not { Length: > 0 } || string.IsNullOrEmpty(tarjeta.UrlCondiciones) || !string.Equals(Convert.ToHexString(SHA256.HashData(tarjeta.TextoCondicionesUtf8)), tarjeta.HuellaCondiciones, StringComparison.Ordinal))
        {
            return ApiResponse<CondicionesTarjetaAceptadas>.Conflict(AppResponseMessages.BusinessErrors.Conflict143, AppResponseCodes.Messages.BusinessErrors.Conflict143);
        }

        return ApiResponse<CondicionesTarjetaAceptadas>.Ok(new CondicionesTarjetaAceptadas(tarjeta.VersionCondiciones, tarjeta.UrlCondiciones, Encoding.UTF8.GetString(tarjeta.TextoCondicionesUtf8), tarjeta.HuellaCondiciones, tarjeta.AceptadoEl), AppResponseMessages.EndpointOperations.TarjetasPagoAceptacion, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoAceptacion);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TarjetaPagoDetalle>> DeshabilitarAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<TarjetaPagoDetalle>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        var tarjetasCuenta = await tarjetas.ListarAsync(cuenta.Value, cancellationToken);
        var tarjeta = tarjetasCuenta.SingleOrDefault(x => x.IdPublico == tarjetaId);
        if (tarjeta is null)
        {
            return ApiResponse<TarjetaPagoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (tarjeta.Estado == EstadoTarjetaPago.Retirada)
        {
            return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(tarjeta), AppResponseMessages.EndpointOperations.TarjetasPagoDeshabilitar, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoDeshabilitar);
        }

        if (tarjeta.Estado != EstadoTarjetaPago.Activa || !await tarjetas.DeshabilitarAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict167, AppResponseCodes.Messages.BusinessErrors.Conflict167);
        }

        tarjeta.Estado = EstadoTarjetaPago.Retirada;
        return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(tarjeta), AppResponseMessages.EndpointOperations.TarjetasPagoDeshabilitar, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoDeshabilitar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TarjetaPagoDetalle>> EliminarEnProveedorAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<TarjetaPagoDetalle>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        var tarjeta = (await tarjetas.ListarAsync(cuenta.Value, cancellationToken)).SingleOrDefault(x => x.IdPublico == tarjetaId);
        if (tarjeta is null)
        {
            return ApiResponse<TarjetaPagoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (tarjeta.EliminacionConfirmadaEl is not null)
        {
            return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(tarjeta), AppResponseMessages.EndpointOperations.TarjetasPagoEliminarEnProveedor, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoEliminarEnProveedor);
        }

        if (tarjeta.Estado != EstadoTarjetaPago.Retirada || tarjeta.TarjetaProtegida is null || tarjeta.EliminacionSolicitadaEl is not null)
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict168, AppResponseCodes.Messages.BusinessErrors.Conflict168);
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        string referencia;
        try
        {
            referencia = protector.Desproteger(cuenta.Value, tarjeta.IdPublico, false, tarjeta.TarjetaProtegida);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict169, AppResponseCodes.Messages.BusinessErrors.Conflict169);
        }

        if (!await tarjetas.ReservarEliminacionAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict170, AppResponseCodes.Messages.BusinessErrors.Conflict170);
        }

        try
        {
            await pasarela.EliminarTarjetaAsync(referencia, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict171, AppResponseCodes.Messages.BusinessErrors.Conflict171);
        }

        if (!await tarjetas.ConfirmarEliminacionAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, CancellationToken.None))
        {
            return ApiResponse<TarjetaPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict172, AppResponseCodes.Messages.BusinessErrors.Conflict172);
        }

        tarjeta.EliminacionConfirmadaEl = reloj.GetUtcNow().UtcDateTime;
        return ApiResponse<TarjetaPagoDetalle>.Ok(Detalle(tarjeta), AppResponseMessages.EndpointOperations.TarjetasPagoEliminarEnProveedor, AppResponseCodes.Messages.EndpointOperations.TarjetasPagoEliminarEnProveedor);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    private static TarjetaPagoDetalle Detalle(TarjetaPago tarjeta)
    {
        return new TarjetaPagoDetalle(tarjeta.IdPublico, tarjeta.Estado, tarjeta.Marca, tarjeta.UltimosCuatro, tarjeta.AceptadoEl, tarjeta.EliminacionSolicitadaEl is not null && tarjeta.EliminacionConfirmadaEl is null, tarjeta.EliminacionConfirmadaEl is not null);
    }
}