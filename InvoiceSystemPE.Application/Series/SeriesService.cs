using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Datos para crear una serie.
/// </summary>
/// <param name="TipoDocumento">Catálogo 01: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
/// <param name="Codigo">Código de 4 caracteres (F001, B001…).</param>
/// <param name="UltimoNumero">
/// Último número ya usado con esta serie en otro sistema (0 si es nueva). El primer comprobante tomará el siguiente.
/// </param>
public sealed record DatosSerie(string TipoDocumento, string Codigo, int? UltimoNumero);

/// <summary>
/// Una serie, como la ve la pantalla.
/// </summary>
/// <param name="TipoDocumento">Código del catálogo 01.</param>
/// <param name="TipoDocumentoNombre">Nombre del tipo ("Factura").</param>
/// <param name="Codigo">Código de la serie.</param>
/// <param name="UltimoNumero">Último número usado.</param>
/// <param name="SiguienteNumero">Número que tomará el próximo comprobante.</param>
/// <param name="Activo">Si se puede usar para emitir.</param>
public sealed record SerieDetalle(string TipoDocumento, string TipoDocumentoNombre, string Codigo, int UltimoNumero, int SiguienteNumero, bool Activo);

/// <summary>
/// Series de numeración de la empresa activa.
/// </summary>
public interface ISeriesService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    ApiResponse<IReadOnlyList<OpcionCatalogo>> TiposDocumento();

    /// <summary>
    /// Todas las series de la empresa, opcionalmente de un solo tipo de documento.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<SerieDetalle>>> ListarAsync(string tipoDocumento, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una serie. No puede repetirse el código dentro del mismo tipo de documento.
    /// </summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="datos">Tipo, código y último número usado.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<SerieDetalle>> CrearAsync(int empresaId, DatosSerie datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva una serie. Una serie desactivada no se ofrece al emitir, pero sus comprobantes se conservan.
    /// Las series no se borran: su numeración es parte de los registros de SUNAT.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<SerieDetalle>> CambiarEstadoAsync(string tipoDocumento, string codigo, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class SeriesService(IRepositorioSeries series, IRegistroAuditoria auditoria) : ISeriesService
{
    /// <inheritdoc />
    public ApiResponse<IReadOnlyList<OpcionCatalogo>> TiposDocumento()
    {
        return ApiResponse<IReadOnlyList<OpcionCatalogo>>.Ok([.. ReglasSerie.TiposDocumento.Select(t => new OpcionCatalogo(t.Key, t.Value))], AppResponseMessages.Operations.DocumentTypesListed, AppResponseCodes.Messages.Operations.DocumentTypesListed);
    }


    /// <summary>
    /// Define el valor constante NoEncontrada.
    /// </summary>

    /// <inheritdoc />
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<SerieDetalle>>> ListarAsync(string tipoDocumento, CancellationToken cancellationToken = default)
    {
        return ApiResponse<IReadOnlyList<SerieDetalle>>.Ok([.. (await series.ListarAsync(TextHelper.Clean(tipoDocumento), cancellationToken)).Select(Mapear)], AppResponseMessages.Operations.SeriesListed, AppResponseCodes.Messages.Operations.SeriesListed);
    }

    /// <inheritdoc />
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<SerieDetalle>> CrearAsync(int empresaId, DatosSerie datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var errores = new ValidationErrors();

        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        var codigo = string.Empty;
        if (!ReglasSerie.TiposDocumento.ContainsKey(tipo))
        {
            errores.SetError("tipoDocumento", AppResponseMessages.Series.ChooseDocumentType, AppResponseCodes.Messages.Series.ChooseDocumentType);
        }
        else
        {
            (codigo, var error) = ReglasSerie.ValidarCodigo(tipo, datos.Codigo);
            if (error is not null)
            {
                errores.SetError("codigo", error, ReglasSerie.CodigoError(tipo, error));
            }
        }

        var ultimo = datos.UltimoNumero ?? 0;
        if (ultimo is < 0 or >= ReglasSerie.NumeroMaximo)
        {
            errores.SetError("ultimoNumero", AppResponseMessages.Series.InvalidLastNumber, AppResponseCodes.Messages.Series.InvalidLastNumber);
        }

        if (errores.Count > 0)
        {
            return ApiResponse<SerieDetalle>.Invalid(errores);
        }

        if (await series.ObtenerAsync(tipo, codigo, cancellationToken) is not null)
        {
            return ApiResponse<SerieDetalle>.Conflict(AppResponseMessages.Dynamic.SeriesAlreadyExists(codigo, ReglasSerie.TiposDocumento[tipo].ToLowerInvariant()), AppResponseCodes.Messages.Dynamic.SeriesAlreadyExists);
        }

        var serie = new Serie { EmpresaId = empresaId, TipoDocumento = tipo, Codigo = codigo, UltimoNumero = ultimo };
        series.Agregar(serie);
        await series.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.SerieCreada, empresaId, nameof(Serie), $"{tipo}-{codigo}", new { UltimoNumero = ultimo }, cancellationToken);

        return ApiResponse<SerieDetalle>.Ok(Mapear(serie), AppResponseMessages.Operations.SeriesCreated, AppResponseCodes.Messages.Operations.SeriesCreated);
    }

    /// <inheritdoc />
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<SerieDetalle>> CambiarEstadoAsync(string tipoDocumento, string codigo, bool activo, CancellationToken cancellationToken = default)
    {
        var serie = await series.ObtenerAsync(tipoDocumento.Trim(), codigo.Trim().ToUpperInvariant(), cancellationToken);
        if (serie is null)
        {
            return ApiResponse<SerieDetalle>.NotFound(AppResponseMessages.Series.NotFound, AppResponseCodes.Messages.Series.NotFound);
        }

        serie.Activo = activo;
        await series.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.SerieEstadoCambiado, serie.EmpresaId, nameof(Serie), $"{serie.TipoDocumento}-{serie.Codigo}", new { Activo = activo }, cancellationToken);

        return ApiResponse<SerieDetalle>.Ok(Mapear(serie), AppResponseMessages.Operations.SeriesStatusUpdated, AppResponseCodes.Messages.Operations.SeriesStatusUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="s">Valor de entrada 's'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SerieDetalle Mapear(Serie s)
    {
        return new(
        s.TipoDocumento,
        ReglasSerie.TiposDocumento.GetValueOrDefault(s.TipoDocumento, s.TipoDocumento),
        s.Codigo,
        s.UltimoNumero,
        s.UltimoNumero + 1,
        s.Activo);
    }
}