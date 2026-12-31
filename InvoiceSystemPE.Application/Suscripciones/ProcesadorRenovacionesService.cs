using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Evalúa un lote acotado de renovaciones para el entorno de prueba.</summary>
public sealed class ProcesadorRenovacionesService(IRepositorioReservasRenovacion reservas, IEnvioRenovacionService envios, IPasarelaCargosRecurrentes pasarela, OpcionesTarjetasPago tarjetas, OpcionesRenovacionAutomatica opciones, TimeProvider reloj) : IProcesadorRenovacionesService
{
    /// <summary>Recorre candidatos con cursor y no reenvía intentos tomados o ambiguos.</summary>
#pragma warning disable S3776
    public async Task<ResultadoLoteRenovaciones> ProcesarLoteAsync(long cursor, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!opciones.Habilitado || !tarjetas.RenovacionPublicada() || !pasarela.Disponible() || opciones.AnticipacionHoras is < 1 or > 744 || opciones.TamanoLote is < 1 or > 100)
        {
            return new ResultadoLoteRenovaciones(0, 0, 0, 0, 0);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var anticipacion = TimeSpan.FromHours(opciones.AnticipacionHoras);
        var candidatos = await reservas.ListarCandidatosAsync(cursor, opciones.TamanoLote, tarjetas.VersionCondicionesRenovacion, ahora, anticipacion, cancellationToken);
        var verificadas = 0;
        var pendientes = 0;
        var errores = 0;
        var ultimoCursor = cursor;
        foreach (var candidato in candidatos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ultimoCursor = candidato.Cursor;
            try
            {
                var reserva = await reservas.ReservarAsync(candidato.AutorizacionId, tarjetas.VersionCondicionesRenovacion, reloj.GetUtcNow().UtcDateTime, anticipacion, cancellationToken);
                if (reserva is null)
                {
                    pendientes++;
                    continue;
                }

                if (reserva.Importe == 0)
                {
                    var periodo = await reservas.AplicarGratuitaAsync(reserva.IdPublico, tarjetas.VersionCondicionesRenovacion, reloj.GetUtcNow().UtcDateTime, cancellationToken);
                    if (periodo is null)
                    {
                        pendientes++;
                    }
                    else
                    {
                        verificadas++;
                    }

                    continue;
                }

                var (intento, _) = await reservas.PrepararIntentoAsync(reserva.IdPublico, tarjetas.VersionCondicionesRenovacion, reloj.GetUtcNow().UtcDateTime, cancellationToken);
                if (intento is null)
                {
                    pendientes++;
                    continue;
                }

                var enviado = await envios.EnviarAsync(reserva.IdPublico, cancellationToken);
                if (enviado.Status && enviado.Value)
                {
                    verificadas++;
                }
                else
                {
                    pendientes++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                // Se cuentan errores sin registrar datos personales o referencias del proveedor.
                errores++;
                // Tras un error de persistencia, el contexto puede conservar cambios sin guardar.
                break;
            }
        }

        return new ResultadoLoteRenovaciones(candidatos.Count == 0 ? 0 : ultimoCursor, verificadas + pendientes + errores, verificadas, pendientes, errores);
    }
}