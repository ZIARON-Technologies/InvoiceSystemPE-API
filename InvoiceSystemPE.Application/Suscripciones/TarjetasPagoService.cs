using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra referencias tokenizadas de prueba sin conservar el token temporal.</summary>
public sealed class TarjetasPagoService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioTarjetasPago tarjetas, IPasarelaTarjetas pasarela, IProtectorReferenciasTarjeta protector, OpcionesTarjetasPago opciones, TimeProvider reloj) : ITarjetasPagoService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeSoloPropietario = "Solo el propietario puede administrar las tarjetas de la cuenta.";

    /// <inheritdoc />
    public async Task<Resultado<CondicionesTarjetaPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken) is null)
        {
            return Resultado<CondicionesTarjetaPublicadas>.Prohibido(MensajeSoloPropietario);
        }

        if (!opciones.TarjetasPublicadas())
        {
            return Resultado<CondicionesTarjetaPublicadas>.Conflicto("Las condiciones para guardar tarjetas aún no están publicadas.");
        }

        return Resultado<CondicionesTarjetaPublicadas>.Ok(new CondicionesTarjetaPublicadas(opciones.VersionCondiciones, opciones.UrlCondiciones, pasarela.Disponible(), opciones.TextoCondiciones, opciones.HuellaCondiciones()));
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<TarjetaPagoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudTarjetaPago solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || !solicitud.AceptaCondiciones || string.IsNullOrWhiteSpace(solicitud.VersionCondiciones) || solicitud.VersionCondiciones.Length > 40)
        {
            return Resultado<TarjetaPagoDetalle>.Invalido("condiciones", "Confirma las condiciones y proporciona una clave de operación válida.");
        }

        var token = solicitud.Token?.Trim();
        if (token is null || !token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.Length <= 9 || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<TarjetaPagoDetalle>.Invalido("token", "El token de tarjeta de prueba no es válido.");
        }

        var contacto = solicitud.Contacto;
        if (contacto is null || new[] { contacto.Nombres, contacto.Apellidos, contacto.Correo, contacto.Direccion, contacto.Ciudad, contacto.CodigoPais, contacto.Telefono }.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 200))
        {
            return Resultado<TarjetaPagoDetalle>.Invalido("contacto", "Completa los datos de contacto para el proveedor de pago.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<TarjetaPagoDetalle>.Prohibido(MensajeSoloPropietario);
        }

        if (!pasarela.Disponible())
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("El registro de tarjetas de prueba no está disponible.");
        }

        if (!opciones.TarjetasPublicadas() || !string.Equals(solicitud.VersionCondiciones.Trim(), opciones.VersionCondiciones, StringComparison.Ordinal) || !string.Equals(solicitud.HuellaCondiciones, opciones.HuellaCondiciones(), StringComparison.Ordinal))
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("Las condiciones para registrar tarjetas no están disponibles o han cambiado.");
        }

        var nueva = new TarjetaPago { CuentaId = cuenta.Value, ClaveIdempotencia = solicitud.ClaveIdempotencia, AceptadoPor = usuarioId, AceptadoEl = reloj.GetUtcNow().UtcDateTime, VersionCondiciones = solicitud.VersionCondiciones.Trim(), TextoCondicionesUtf8 = Encoding.UTF8.GetBytes(opciones.TextoCondiciones), HuellaCondiciones = opciones.HuellaCondiciones(), UrlCondiciones = opciones.UrlCondiciones, Estado = EstadoTarjetaPago.Preparando };
        var (tarjeta, creada) = await tarjetas.ReservarAsync(nueva, cancellationToken);
        if (!creada)
        {
            if (tarjeta.AceptadoPor != usuarioId || tarjeta.VersionCondiciones != nueva.VersionCondiciones || tarjeta.HuellaCondiciones != nueva.HuellaCondiciones)
            {
                return Resultado<TarjetaPagoDetalle>.Conflicto("La clave de operación ya se utilizó con otras condiciones.");
            }

            return Resultado<TarjetaPagoDetalle>.Ok(Detalle(tarjeta));
        }

        try
        {
            var cliente = await pasarela.CrearClienteAsync(contacto, cancellationToken);
            var clienteProtegido = protector.Proteger(cuenta.Value, nueva.IdPublico, true, cliente);
            if (!await tarjetas.GuardarClienteAsync(nueva.Id, clienteProtegido, CancellationToken.None))
            {
                throw new InvalidOperationException("La reserva de tarjeta cambió durante el registro.");
            }

            var respuesta = await pasarela.CrearTarjetaAsync(cliente, token, cancellationToken);
            if (respuesta is null || respuesta.ClienteId != cliente || string.IsNullOrWhiteSpace(respuesta.Id) || string.IsNullOrWhiteSpace(respuesta.Marca) || respuesta.Marca.Length > 40 || respuesta.UltimosCuatro?.Length != 4 || !respuesta.UltimosCuatro.All(char.IsAsciiDigit))
            {
                throw new InvalidOperationException("La respuesta del proveedor no coincide con el cliente.");
            }

            var tarjetaProtegida = protector.Proteger(cuenta.Value, nueva.IdPublico, false, respuesta.Id);
            if (!await tarjetas.ActivarAsync(nueva.Id, tarjetaProtegida, respuesta.Marca, respuesta.UltimosCuatro, CancellationToken.None))
            {
                throw new InvalidOperationException("La reserva de tarjeta cambió durante el registro.");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            // Una respuesta ambigua puede representar una operación recibida: nunca se reenvía el token.
            await tarjetas.MarcarDesconocidaAsync(nueva.Id, CancellationToken.None);
        }

        var actual = (await tarjetas.ListarAsync(cuenta.Value, CancellationToken.None)).Single(x => x.Id == nueva.Id);
        return Resultado<TarjetaPagoDetalle>.Ok(Detalle(actual));
    }

    /// <inheritdoc />
    public async Task<Resultado<IReadOnlyList<TarjetaPagoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<IReadOnlyList<TarjetaPagoDetalle>>.Prohibido("Solo el propietario puede consultar las tarjetas de la cuenta.");
        }

        var lista = await tarjetas.ListarAsync(cuenta.Value, cancellationToken);
        return Resultado<IReadOnlyList<TarjetaPagoDetalle>>.Ok([.. lista.Select(Detalle)]);
    }

    /// <inheritdoc />
    public async Task<Resultado<CondicionesTarjetaAceptadas>> AceptacionAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CondicionesTarjetaAceptadas>.Prohibido("Solo el propietario puede consultar las condiciones aceptadas.");
        }

        var tarjeta = await tarjetas.ObtenerCondicionesAsync(cuenta.Value, tarjetaId, cancellationToken);
        if (tarjeta is null)
        {
            return Resultado<CondicionesTarjetaAceptadas>.NoEncontrado("No encontramos la tarjeta en esta cuenta.");
        }

        if (tarjeta.TextoCondicionesUtf8 is not { Length: > 0 } || string.IsNullOrEmpty(tarjeta.UrlCondiciones) || !string.Equals(Convert.ToHexString(SHA256.HashData(tarjeta.TextoCondicionesUtf8)), tarjeta.HuellaCondiciones, StringComparison.Ordinal))
        {
            return Resultado<CondicionesTarjetaAceptadas>.Conflicto("No se pudo verificar la integridad de las condiciones aceptadas.");
        }

        return Resultado<CondicionesTarjetaAceptadas>.Ok(new CondicionesTarjetaAceptadas(tarjeta.VersionCondiciones, tarjeta.UrlCondiciones, Encoding.UTF8.GetString(tarjeta.TextoCondicionesUtf8), tarjeta.HuellaCondiciones, tarjeta.AceptadoEl));
    }

    /// <inheritdoc />
    public async Task<Resultado<TarjetaPagoDetalle>> DeshabilitarAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<TarjetaPagoDetalle>.Prohibido(MensajeSoloPropietario);
        }

        var tarjetasCuenta = await tarjetas.ListarAsync(cuenta.Value, cancellationToken);
        var tarjeta = tarjetasCuenta.SingleOrDefault(x => x.IdPublico == tarjetaId);
        if (tarjeta is null)
        {
            return Resultado<TarjetaPagoDetalle>.NoEncontrado("No encontramos la tarjeta en esta cuenta.");
        }

        if (tarjeta.Estado == EstadoTarjetaPago.Retirada)
        {
            return Resultado<TarjetaPagoDetalle>.Ok(Detalle(tarjeta));
        }

        if (tarjeta.Estado != EstadoTarjetaPago.Activa || !await tarjetas.DeshabilitarAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La tarjeta cambió de estado o tiene una autorización de renovación vigente. Revócala antes de deshabilitarla.");
        }

        tarjeta.Estado = EstadoTarjetaPago.Retirada;
        return Resultado<TarjetaPagoDetalle>.Ok(Detalle(tarjeta));
    }

    /// <inheritdoc />
    public async Task<Resultado<TarjetaPagoDetalle>> EliminarEnProveedorAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<TarjetaPagoDetalle>.Prohibido(MensajeSoloPropietario);
        }

        var tarjeta = (await tarjetas.ListarAsync(cuenta.Value, cancellationToken)).SingleOrDefault(x => x.IdPublico == tarjetaId);
        if (tarjeta is null)
        {
            return Resultado<TarjetaPagoDetalle>.NoEncontrado("No encontramos la tarjeta en esta cuenta.");
        }

        if (tarjeta.EliminacionConfirmadaEl is not null)
        {
            return Resultado<TarjetaPagoDetalle>.Ok(Detalle(tarjeta));
        }

        if (tarjeta.Estado != EstadoTarjetaPago.Retirada || tarjeta.TarjetaProtegida is null || tarjeta.EliminacionSolicitadaEl is not null)
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La tarjeta debe estar deshabilitada y sin otra eliminación pendiente.");
        }

        if (!pasarela.Disponible())
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La pasarela de prueba no está disponible.");
        }

        string referencia;
        try
        {
            referencia = protector.Desproteger(cuenta.Value, tarjeta.IdPublico, false, tarjeta.TarjetaProtegida);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La referencia requiere revisión antes de eliminarla.");
        }

        if (!await tarjetas.ReservarEliminacionAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La tarjeta cambió o ya tiene una eliminación pendiente.");
        }

        try
        {
            await pasarela.EliminarTarjetaAsync(referencia, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La eliminación quedó pendiente de conciliación; no se reenviará automáticamente.");
        }

        if (!await tarjetas.ConfirmarEliminacionAsync(cuenta.Value, tarjetaId, reloj.GetUtcNow().UtcDateTime, CancellationToken.None))
        {
            return Resultado<TarjetaPagoDetalle>.Conflicto("La confirmación requiere revisión.");
        }

        tarjeta.EliminacionConfirmadaEl = reloj.GetUtcNow().UtcDateTime;
        return Resultado<TarjetaPagoDetalle>.Ok(Detalle(tarjeta));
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