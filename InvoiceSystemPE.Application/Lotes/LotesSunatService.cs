using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Globalization;

namespace InvoiceSystemPE.Application.Lotes;

/// <summary>
/// Solicitud de anulación de un comprobante aceptado.
/// </summary>
public sealed record SolicitudAnulacion(string Motivo);

/// <summary>
/// Resultado de crear un lote RA o RC.
/// </summary>
public sealed record LoteCreado(string Tipo, string Identificador, EstadoEnvioLote Estado);

public interface ILotesSunatService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobanteIdPublico">Valor de entrada 'comprobanteIdPublico'.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<LoteCreado>> AnularAsync(Guid comprobanteIdPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default);
}

/// <summary>
/// Construye el lote que SUNAT exige para anular un comprobante aceptado.
/// </summary>
public sealed class LotesSunatService(IRepositorioLotesSunat lotes, IRegistroAuditoria auditoria, TimeProvider reloj) : ILotesSunatService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return lotes.ListarAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var lote = await lotes.ObtenerAsync(identificador, cancellationToken);

        return lote is null ? Resultado<LoteSunatDetalle>.NoEncontrado("No encontramos el lote.") : Resultado<LoteSunatDetalle>.Ok(lote);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobanteIdPublico">Valor de entrada 'comprobanteIdPublico'.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<LoteCreado>> AnularAsync(Guid comprobanteIdPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken = default)
    {
        var comprobante = await lotes.ObtenerComprobanteAsync(comprobanteIdPublico, cancellationToken);
        if (comprobante is null)
        {
            return Resultado<LoteCreado>.NoEncontrado("No encontramos el comprobante.");
        }

        if (comprobante.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return Resultado<LoteCreado>.Conflicto("Solo puedes anular un comprobante aceptado por SUNAT.");
        }

        var motivo = Texto.Limpiar(solicitud?.Motivo);
        if (motivo is null || motivo.Length > 100 || motivo.Any(char.IsControl))
        {
            return Resultado<LoteCreado>.Invalido("motivo", "Escribe un motivo de hasta 100 caracteres, sin saltos de línea.");
        }

        var hoy = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5));
        var referencia = DateOnly.FromDateTime(comprobante.FechaEmision);
        if (comprobante.TipoDocumento == TipoDocumento.Boleta)
        {
            var correlativo = await lotes.SiguienteCorrelativoAsync(comprobante.EmpresaId, hoy, false, cancellationToken);
            var id = $"RC-{hoy.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{correlativo}";
            var resumen = new ResumenDiario { EmpresaId = comprobante.EmpresaId, FechaGeneracion = hoy, FechaReferencia = referencia, Correlativo = correlativo, Identificador = id };
            resumen.Detalles.Add(new ResumenDiarioDetalle { EmpresaId = comprobante.EmpresaId, ComprobanteId = comprobante.Id, Condicion = CondicionResumen.Anular });
            lotes.Agregar(resumen);
            await lotes.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteAnulacionSolicitada, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
                new { Lote = id, comprobante.Serie, comprobante.Numero }, cancellationToken);
            return Resultado<LoteCreado>.Ok(new LoteCreado("resumen", id, resumen.Estado));
        }

        var numero = await lotes.SiguienteCorrelativoAsync(comprobante.EmpresaId, hoy, true, cancellationToken);
        var identificador = $"RA-{hoy.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{numero}";
        var baja = new ComunicacionBaja { EmpresaId = comprobante.EmpresaId, FechaGeneracion = hoy, FechaReferencia = referencia, Correlativo = numero, Identificador = identificador };
        baja.Detalles.Add(new ComunicacionBajaDetalle { EmpresaId = comprobante.EmpresaId, ComprobanteId = comprobante.Id, Motivo = motivo });
        lotes.Agregar(baja);
        await lotes.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteAnulacionSolicitada, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
            new { Lote = identificador, comprobante.Serie, comprobante.Numero, Motivo = motivo }, cancellationToken);

        return Resultado<LoteCreado>.Ok(new LoteCreado("baja", identificador, baja.Estado));
    }
}