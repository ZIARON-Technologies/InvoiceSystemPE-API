using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta una referencia de prueba al proveedor antes de intentar aplicarla.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class ConciliacionAdministrativaService(IRepositorioUsuarios usuarios, IRepositorioIntentosPago intentos, IRegistroAuditoria auditoria, IPasarelaOrdenes ordenes, IPasarelaCargos pasarelaCargos, ICheckoutService checkout, ICargosTokenizadosService cargos, TimeProvider reloj, OpcionesConciliacionPagos opcionesConciliacion = null)
{
    /// <summary>Conciliación administrativa auditada sin reenviar ni crear cargos.</summary>
#pragma warning disable S3776
    public async Task<Resultado<bool>> ConciliarAsync(Guid operadorId, Guid ordenId, SolicitudConciliacionAdministrativa solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        var motivo = solicitud?.Motivo?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500 || string.IsNullOrWhiteSpace(referencia) || referencia.Length > 100
            || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || !(referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.StartsWith("chr_test_", StringComparison.Ordinal)))
        {
            return Resultado<bool>.Invalido("solicitud", "Indica la orden, una referencia de prueba válida y el motivo de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio == MedioIntentoPago.Orden && !referencia.StartsWith("ord_test_", StringComparison.Ordinal)
            || (intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) && !referencia.StartsWith("chr_test_", StringComparison.Ordinal))
        {
            return Resultado<bool>.NoEncontrado("No encontramos un intento compatible con la referencia.");
        }

        await auditoria.RegistrarAsync(new Auditoria { CuentaId = intento.Orden.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.pagos.conciliar", Entidad = nameof(IntentoPago), EntidadId = intento.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { Motivo = motivo }), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            if (intento.Medio == MedioIntentoPago.Orden && ordenes.Disponible())
            {
                var orden = await ordenes.ConsultarAsync(referencia, cancellationToken);
                if (orden is null || orden.Id != referencia || orden.Numero != ordenId.ToString("N"))
                {
                    return Resultado<bool>.Conflicto("La referencia no coincide con la orden consultada.");
                }

                return await checkout.ProcesarOrdenConsultadaAsync(orden, cancellationToken);
            }

            if ((intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) && pasarelaCargos.Disponible())
            {
                var cargo = await pasarelaCargos.ConsultarAsync(referencia, cancellationToken);
                if (cargo is null || cargo.Id != referencia || cargo.OrdenId != ordenId)
                {
                    return Resultado<bool>.Conflicto("La referencia no coincide con el cargo consultado.");
                }

                return await cargos.ProcesarCargoConsultadoAsync(cargo, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<bool>.Conflicto("No se pudo verificar la referencia con el proveedor. Inténtalo más tarde.");
        }

        return Resultado<bool>.Conflicto("La pasarela de prueba no está disponible.");
    }

    /// <summary>
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos. Nunca reenvía ni anula un
    /// cobro: exige que el operador confirme que revisó el proveedor y, si el intento tiene referencia de Culqi y la
    /// pasarela está disponible, la consulta primero y se niega si el proveedor informa pago o no responde. Un cobro que
    /// llegue después queda para revisión y no activa nada.
    /// </summary>
    /// <param name="operadorId">Operador de plataforma (permiso de resolver pagos y MFA).</param>
    /// <param name="ordenId">Orden del intento.</param>
    /// <param name="solicitud">Motivo y confirmación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
#pragma warning disable S3776 // Cada comprobación responde con su mensaje.
    public async Task<Resultado<bool>> CerrarSinPagoAsync(Guid operadorId, Guid ordenId, SolicitudCierreIntento solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (ordenId == Guid.Empty || solicitud is not { ConfirmaSinCobro: true } || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return Resultado<bool>.Invalido("solicitud", "Indica el motivo y confirma que revisaste en el proveedor que no hubo cobro.");
        }

        if (opcionesConciliacion is not { HorasGraciaCierre: > 0 and <= 8760 })
        {
            return Resultado<bool>.Conflicto("El cierre de intentos está deshabilitado hasta definir el plazo de gracia (Pagos:Conciliacion:HorasGraciaCierre).");
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null)
        {
            return Resultado<bool>.NoEncontrado("No encontramos un intento de pago para la orden.");
        }

        // Con referencia de Culqi y pasarela disponible, el proveedor tiene la última palabra antes de cerrar.
        if (intento.ReferenciaProveedor is { } referencia)
        {
            try
            {
                if (intento.Medio == MedioIntentoPago.Orden && ordenes.Disponible())
                {
                    var orden = await ordenes.ConsultarAsync(referencia, cancellationToken);
                    // Solo estados que en Culqi indican que la orden ya no se cobró; cualquier otro (incluido uno nuevo) se rechaza.
                    if (orden is null || orden.Id != referencia || orden.Estado is not ("pending" or "expired" or "deleted"))
                    {
                        return Resultado<bool>.Conflicto("El proveedor informa un pago o no confirma la orden: concíliala en lugar de cerrarla.");
                    }
                }
                else if (intento.Medio is MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente && pasarelaCargos.Disponible())
                {
                    var cargo = await pasarelaCargos.ConsultarAsync(referencia, cancellationToken);
                    if (cargo is null || cargo.Id != referencia || cargo.Pagado || cargo.Capturado)
                    {
                        return Resultado<bool>.Conflicto("El proveedor informa un cobro o no confirma el cargo: concílialo en lugar de cerrarlo.");
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return Resultado<bool>.Conflicto("No se pudo consultar al proveedor; el intento sigue abierto. Inténtalo más tarde.");
            }
        }

        var resultado = await intentos.CerrarSinPagoAsync(ordenId, operadorId, motivo, TimeSpan.FromHours(opcionesConciliacion.HorasGraciaCierre), reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return resultado switch
        {
            ResultadoCierreIntento.Cerrado => Resultado<bool>.Ok(true),
            ResultadoCierreIntento.NoEncontrado => Resultado<bool>.NoEncontrado("No encontramos un intento de pago para la orden."),
            ResultadoCierreIntento.TienePago => Resultado<bool>.Conflicto("El intento tiene un pago verificado: concílialo en lugar de cerrarlo."),
            ResultadoCierreIntento.NoVencido => Resultado<bool>.Conflicto("Todavía puede llegar un cobro de este intento. Espera a que venza el plazo de gracia."),
            ResultadoCierreIntento.OperadorNoValido => Resultado<bool>.Prohibido("El operador no está disponible."),
            _ => Resultado<bool>.Conflicto("El estado del intento no permite cerrarlo.")
        };
    }
}