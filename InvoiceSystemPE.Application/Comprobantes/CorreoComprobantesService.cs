using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>Correo al que se envía el comprobante; si se omite, se usa el del cliente del comprobante.</summary>
/// <param name="Correo">Correo de destino (opcional).</param>
public sealed record SolicitudEnvioCorreo(string Correo);

/// <summary>Envía al cliente el comprobante electrónico aceptado, con el PDF y el XML adjuntos.</summary>
public interface ICorreoComprobantesService
{
    /// <summary>
    /// Envía el comprobante de la empresa activa. Solo comprobantes aceptados por SUNAT (con o sin observaciones);
    /// 409 si no hay medio de correo configurado.
    /// </summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioIdPublico">Quien lo envía (auditoría).</param>
    /// <param name="idPublico">Comprobante.</param>
    /// <param name="solicitud">Correo de destino (opcional).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El correo al que se envió.</returns>
    Task<ApiResponse<DestinoRespuesta>> EnviarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, SolicitudEnvioCorreo solicitud, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Dependencias inyectadas: repositorios, generador de PDF con logo, correo, auditoría y reloj.")]
public sealed class CorreoComprobantesService(
    IRepositorioComprobantes comprobantes,
    IRepositorioEmpresas empresas,
    IRepositorioUsuarios usuarios,
    IGeneradorPdfComprobante generadorPdf,
    IAlmacenamientoArchivos almacenamiento,
    IServicioCorreo correo,
    IRegistroAuditoria auditoria,
    TimeProvider reloj) : ICorreoComprobantesService
{
    /// <inheritdoc />
    public async Task<ApiResponse<DestinoRespuesta>> EnviarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, SolicitudEnvioCorreo solicitud, CancellationToken cancellationToken = default)
    {
        if (!correo.Disponible)
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict012, AppResponseCodes.Messages.BusinessErrors.Conflict012);
        }

        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null || comprobante.EmpresaId != empresaId)
        {
            return ApiResponse<DestinoRespuesta>.NotFound(AppResponseMessages.BusinessErrors.NotFound001, AppResponseCodes.Messages.BusinessErrors.NotFound001);
        }

        if (comprobante.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict013, AppResponseCodes.Messages.BusinessErrors.Conflict013);
        }

        var destino = ReglasCuenta.NormalizarCorreo(string.IsNullOrWhiteSpace(solicitud?.Correo) ? comprobante.ClienteCorreo : solicitud.Correo);
        if (!ReglasCuenta.EsCorreoValido(destino))
        {
            return ApiResponse<DestinoRespuesta>.Invalid("correo", AppResponseMessages.BusinessErrors.Validation036, AppResponseCodes.Messages.BusinessErrors.Validation036);
        }

        var empresa = await empresas.ObtenerAsync(comprobante.EmpresaId, cancellationToken);
        var xml = comprobante.RutaXml is null ? null : await almacenamiento.LeerAsync(comprobante.RutaXml, cancellationToken);
        if (empresa is null || xml is null)
        {
            return ApiResponse<DestinoRespuesta>.Conflict(AppResponseMessages.BusinessErrors.Conflict014, AppResponseCodes.Messages.BusinessErrors.Conflict014);
        }

        var serieNumero = $"{comprobante.Serie}-{comprobante.Numero:00000000}";
        var nombreBase = $"{empresa.Ruc}-{comprobante.TipoDocumento}-{serieNumero}";
        var pdf = generadorPdf.Generar(comprobante, empresa, FormatoPdfComprobante.A4, await Empresas.LogoEmpresaService.LeerAsync(almacenamiento, empresa, cancellationToken));
        var tipo = ReglasSerie.TiposDocumento.TryGetValue(comprobante.TipoDocumento, out var nombreTipo) ? nombreTipo : AppResponseMessages.DocumentMessages.Message005;

        await correo.EnviarAsync(new CorreoComprobante(
            destino,
            comprobante.ClienteNombre,
            empresa.RazonSocial,
            empresa.Ruc,
            tipo,
            serieNumero,
            DateOnly.FromDateTime(comprobante.FechaEmision),
            comprobante.Moneda,
            comprobante.Total,
            [new AdjuntoCorreo($"{nombreBase}.pdf", "application/pdf", pdf), new AdjuntoCorreo($"{nombreBase}.xml", "application/xml", xml)]),
            cancellationToken);

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria
        {
            CuentaId = empresa.CuentaId,
            EmpresaId = empresa.Id,
            UsuarioId = usuario?.Id,
            Accion = AccionesAuditoria.ComprobanteCorreoEnviado,
            Entidad = nameof(Comprobante),
            EntidadId = comprobante.IdPublico.ToString(),
            Detalle = System.Text.Json.JsonSerializer.Serialize(new { comprobante.TipoDocumento, comprobante.Serie, comprobante.Numero }),
            Fecha = reloj.GetUtcNow().UtcDateTime
        }, cancellationToken);

        return ApiResponse<DestinoRespuesta>.Ok(new DestinoRespuesta(destino), AppResponseMessages.DocumentOperations.EmailRequestProcessed, AppResponseCodes.Messages.DocumentOperations.EmailRequestProcessed);
    }
}