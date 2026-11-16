using System.Globalization;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Lotes;

/// <summary>Solicitud de anulación de un comprobante aceptado.</summary>
public sealed record SolicitudAnulacion(string? Motivo);

/// <summary>Resultado de crear un lote RA o RC.</summary>
public sealed record LoteCreado(string Tipo, string Identificador, EstadoEnvioLote Estado);

public interface ILotesSunatService
{
    Task<Resultado<LoteCreado>> AnularAsync(Guid comprobanteIdPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Resultado<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default);
}

/// <summary>Construye el lote que SUNAT exige para anular un comprobante aceptado.</summary>
public sealed class LotesSunatService(IRepositorioLotesSunat lotes, TimeProvider reloj) : ILotesSunatService
{
    public Task<IReadOnlyList<LoteSunatResumen>> ListarAsync(CancellationToken cancellationToken = default) => lotes.ListarAsync(cancellationToken);

    public async Task<Resultado<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var lote = await lotes.ObtenerAsync(identificador, cancellationToken);
        return lote is null ? Resultado<LoteSunatDetalle>.NoEncontrado("No encontramos el lote.") : Resultado<LoteSunatDetalle>.Ok(lote);
    }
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
            return Resultado<LoteCreado>.Ok(new LoteCreado("resumen", id, resumen.Estado));
        }

        var numero = await lotes.SiguienteCorrelativoAsync(comprobante.EmpresaId, hoy, true, cancellationToken);
        var identificador = $"RA-{hoy.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{numero}";
        var baja = new ComunicacionBaja { EmpresaId = comprobante.EmpresaId, FechaGeneracion = hoy, FechaReferencia = referencia, Correlativo = numero, Identificador = identificador };
        baja.Detalles.Add(new ComunicacionBajaDetalle { EmpresaId = comprobante.EmpresaId, ComprobanteId = comprobante.Id, Motivo = motivo });
        lotes.Agregar(baja);
        await lotes.GuardarCambiosAsync(cancellationToken);
        return Resultado<LoteCreado>.Ok(new LoteCreado("baja", identificador, baja.Estado));
    }
}