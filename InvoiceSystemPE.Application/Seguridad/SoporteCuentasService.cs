using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>
/// Operaciones de soporte de ZIARON sobre una cuenta de usuario, para cuando la persona no puede recuperarla sola
/// (perdió su teléfono y sus códigos, o es dueña de la cuenta y no hay otro administrador). Hoy se ejecutan desde la
/// línea de comandos del servidor (<c>soporte restablecer-acceso</c>), después de verificar la identidad según el
/// procedimiento de <c>docs/SOPORTE-RECUPERACION.md</c>; más adelante, desde el panel interno con MFA y auditoría.
/// </summary>
public interface ISoporteCuentasService
{
    /// <summary>
    /// Genera una contraseña temporal nueva, desactiva la verificación en dos pasos, quita bloqueos y cierra todas las
    /// sesiones de la cuenta. Registra quién lo pidió y el número de ticket en la auditoría.
    /// </summary>
    /// <param name="correo">Correo de la cuenta.</param>
    /// <param name="ticket">Número de ticket o referencia del pedido (sin datos personales).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal (se entrega a la persona por un canal seguro y la cambia al entrar).</returns>
    Task<Resultado<AccesoRestablecido>> RestablecerAccesoAsync(string correo, string ticket, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class SoporteCuentasService(
    IRepositorioUsuarios usuarios,
    IRepositorioSeguridadCuenta seguridadCuenta,
    IHasherClave hasher,
    IAvisosSeguridad avisos,
    TimeProvider reloj) : ISoporteCuentasService
{
    /// <summary>Largo máximo de la referencia del ticket que se guarda en la auditoría.</summary>
    private const int TicketMaximo = 40;

    /// <inheritdoc />
    public async Task<Resultado<AccesoRestablecido>> RestablecerAccesoAsync(string correo, string ticket, CancellationToken cancellationToken = default)
    {
        var referencia = Texto.Limpiar(ticket);
        if (referencia is null || referencia.Length > TicketMaximo || referencia.Any(c => c is '"' or '\\' || char.IsControl(c)))
        {
            return Resultado<AccesoRestablecido>.Invalido("ticket", $"Indica el número de ticket (máximo {TicketMaximo} caracteres, sin comillas).");
        }

        var usuario = await usuarios.ObtenerPorCorreoAsync(ReglasCuenta.NormalizarCorreo(correo), cancellationToken);
        if (usuario is null)
        {
            return Resultado<AccesoRestablecido>.NoEncontrado("No existe una cuenta con ese correo.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resultado = await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo)
            {
                return Resultado<AccesoRestablecido>.Conflicto("La cuenta está desactivada: reactívala antes de restablecer el acceso.");
            }

            var claveTemporal = ClavesTemporales.Generar();
            var teniaVerificacion = usuario.MfaHabilitado;
            Restablecer(usuario, hasher.Generar(claveTemporal));
            await seguridadCuenta.EliminarCodigosRecuperacionAsync(usuario.Id, cancellationToken);
            await seguridadCuenta.InvalidarDesafiosAsync(usuario.Id, ahora, cancellationToken);
            await seguridadCuenta.InvalidarCodigosAsync(usuario.Id, PropositoCodigoVerificacion.RecuperacionClave, ahora, cancellationToken);
            await usuarios.RevocarTokensAsync(usuario.Id, ahora, MotivoRevocacion.Seguridad, cancellationToken: cancellationToken);
            await usuarios.GuardarCambiosAsync(cancellationToken);
            await avisos.RegistrarAsync(usuario, AccionesAuditoria.AccesoRestablecido, ahora, $"{{\"origen\":\"soporte\",\"ticket\":\"{referencia}\"}}", cancellationToken);

            return Resultado<AccesoRestablecido>.Ok(new AccesoRestablecido(claveTemporal, teniaVerificacion));
        }, cancellationToken);

        if (resultado.Exito)
        {
            await avisos.NotificarAsync(usuario, TipoAvisoSeguridad.AccesoRestablecido, ahora, cancellationToken);
        }

        return resultado;
    }

    /// <summary>Contraseña temporal nueva, sin verificación en dos pasos ni bloqueos.</summary>
    /// <param name="usuario">Cuenta a restablecer.</param>
    /// <param name="hashClaveTemporal">Hash de la contraseña temporal.</param>
    internal static void Restablecer(Usuario usuario, string hashClaveTemporal)
    {
        usuario.PasswordHash = hashClaveTemporal;
        usuario.DebeCambiarClave = true;
        usuario.IntentosFallidos = 0;
        usuario.BloqueosConsecutivos = 0;
        usuario.UltimoIntentoFallido = null;
        usuario.BloqueadoHasta = null;
        usuario.HashTokenRecuperacionClave = null;
        usuario.TokenRecuperacionClaveExpira = null;
        usuario.MfaHabilitado = false;
        usuario.SecretoTotpProtegido = null;
        usuario.SecretoTotpPendienteProtegido = null;
        usuario.TotpPendienteExpira = null;
        usuario.UltimoIntervaloTotpAceptado = null;
    }
}