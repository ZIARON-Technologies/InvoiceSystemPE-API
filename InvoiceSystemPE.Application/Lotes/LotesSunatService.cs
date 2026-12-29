using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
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
    Task<ApiResponse<LoteCreado>> AnularAsync(Guid comprobanteIdPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<LoteSunatResumen>>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default);
}

/// <summary>
/// Construye el lote que SUNAT exige para anular un comprobante aceptado.
/// </summary>
public sealed class LotesSunatService(IRepositorioLotesSunat lotes, IRepositorioComprobantes comprobantes, IRegistroAuditoria auditoria, TimeProvider reloj) : ILotesSunatService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<LoteSunatResumen>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var resultado = await lotes.ListarAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<LoteSunatResumen>>.Ok(resultado, AppResponseMessages.EndpointOperations.LotesListar, AppResponseCodes.Messages.EndpointOperations.LotesListar);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<LoteSunatDetalle>> ObtenerAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var lote = await lotes.ObtenerAsync(identificador, cancellationToken);

        return lote is null ? ApiResponse<LoteSunatDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound014, AppResponseCodes.Messages.BusinessErrors.NotFound014) : ApiResponse<LoteSunatDetalle>.Ok(lote, AppResponseMessages.EndpointOperations.LotesObtener, AppResponseCodes.Messages.EndpointOperations.LotesObtener);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobanteIdPublico">Valor de entrada 'comprobanteIdPublico'.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<LoteCreado>> AnularAsync(Guid comprobanteIdPublico, SolicitudAnulacion solicitud, CancellationToken cancellationToken = default)
    {
        var comprobante = await lotes.ObtenerComprobanteAsync(comprobanteIdPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<LoteCreado>.NotFound(AppResponseMessages.BusinessErrors.NotFound001, AppResponseCodes.Messages.BusinessErrors.NotFound001);
        }

        if (comprobante.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return ApiResponse<LoteCreado>.Conflict(AppResponseMessages.BusinessErrors.Conflict023, AppResponseCodes.Messages.BusinessErrors.Conflict023);
        }

        var motivo = TextHelper.Clean(solicitud?.Motivo);
        if (motivo is null || motivo.Length > 100 || motivo.Any(char.IsControl))
        {
            return ApiResponse<LoteCreado>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation058, AppResponseCodes.Messages.BusinessErrors.Validation058);
        }

        // Con la cuenta bloqueada (el mismo bloqueo que la emisión): un segundo pedido de baja del mismo comprobante
        // (doble clic, reintento o dos usuarios) espera al primero y ve su baja en proceso; una nota emitida al mismo
        // tiempo también se ve. Sin confirmar, cualquier rechazo deshace la transacción.
        await using var transaccion = await comprobantes.IniciarTransaccionAsync(cancellationToken);
        await comprobantes.BloquearCuentaDeEmpresaAsync(comprobante.EmpresaId, cancellationToken);
        if (await lotes.AnulacionEnProcesoAsync(comprobante.Id, cancellationToken))
        {
            return ApiResponse<LoteCreado>.Conflict(AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        var hoy = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime.AddHours(-5));

        // Plazo de 7 días, notas vigentes y nota de crédito total: las mismas reglas que muestra el detalle.
        var situacion = (await comprobantes.ObtenerSituacionAsync([comprobante.Id], cancellationToken)).GetValueOrDefault(comprobante.Id);
        var acciones = ReglasOperacionesComprobante.Evaluar(comprobante, situacion, hoy);
        if (!acciones.PuedeAnular)
        {
            var mensaje = acciones.MotivoNoAnular ?? AppResponseMessages.BusinessErrors.Conflict023;
            return ApiResponse<LoteCreado>.Conflict(mensaje, CodigoMotivo(mensaje));
        }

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
            await transaccion.ConfirmarAsync(cancellationToken);
            return ApiResponse<LoteCreado>.Ok(new LoteCreado("resumen", id, resumen.Estado), AppResponseMessages.DocumentOperations.CancellationRequested, AppResponseCodes.Messages.DocumentOperations.CancellationRequested);
        }

        var numero = await lotes.SiguienteCorrelativoAsync(comprobante.EmpresaId, hoy, true, cancellationToken);
        var identificador = $"RA-{hoy.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{numero}";
        var baja = new ComunicacionBaja { EmpresaId = comprobante.EmpresaId, FechaGeneracion = hoy, FechaReferencia = referencia, Correlativo = numero, Identificador = identificador };
        baja.Detalles.Add(new ComunicacionBajaDetalle { EmpresaId = comprobante.EmpresaId, ComprobanteId = comprobante.Id, Motivo = motivo });
        lotes.Agregar(baja);
        await lotes.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteAnulacionSolicitada, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
            new { Lote = identificador, comprobante.Serie, comprobante.Numero, Motivo = motivo }, cancellationToken);
        await transaccion.ConfirmarAsync(cancellationToken);

        return ApiResponse<LoteCreado>.Ok(new LoteCreado("baja", identificador, baja.Estado), AppResponseMessages.DocumentOperations.CancellationRequested, AppResponseCodes.Messages.DocumentOperations.CancellationRequested);
    }

    /// <summary>Código estable del motivo por el que no se puede dar de baja.</summary>
    /// <param name="mensaje">Mensaje del motivo.</param>
    /// <returns>El código del mensaje.</returns>
    private static string CodigoMotivo(string mensaje)
    {
        return mensaje switch
        {
            AppResponseMessages.BusinessErrors.Conflict180 => AppResponseCodes.Messages.BusinessErrors.Conflict180,
            AppResponseMessages.BusinessErrors.Conflict181 => AppResponseCodes.Messages.BusinessErrors.Conflict181,
            AppResponseMessages.BusinessErrors.Conflict182 => AppResponseCodes.Messages.BusinessErrors.Conflict182,
            _ => AppResponseCodes.Messages.BusinessErrors.Conflict023
        };
    }
}