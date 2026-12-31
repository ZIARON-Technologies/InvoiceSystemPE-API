using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Series de numeración de la empresa activa.
/// </summary>
public sealed class DocumentSeriesService(IDocumentSeriesRepository documentSeriesRepository, IAuditLog audit) : IDocumentSeriesService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    public ApiResponse<IReadOnlyList<CatalogOption>> DocumentTypes()
    {
        return ApiResponse<IReadOnlyList<CatalogOption>>.Ok([.. DocumentSeriesRules.DocumentTypes.Select(t => new CatalogOption(t.Key, t.Value))], AppResponseMessages.Operations.DocumentTypesListed, AppResponseCodes.Messages.Operations.DocumentTypesListed);
    }


    /// <summary>
    /// Define el valor constante NoEncontrada.
    /// </summary>

    /// <summary>
    /// Todas las series de la empresa, opcionalmente de un solo tipo de documento.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<DocumentSeriesDetail>>> ListAsync(string documentType, CancellationToken cancellationToken = default)
    {
        return ApiResponse<IReadOnlyList<DocumentSeriesDetail>>.Ok([.. (await documentSeriesRepository.ListAsync(TextHelper.Clean(documentType), cancellationToken)).Select(Map)], AppResponseMessages.Operations.SeriesListed, AppResponseCodes.Messages.Operations.SeriesListed);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DocumentSeriesDetail>> CreateAsync(int companyId, DocumentSeriesData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var errors = new ValidationErrors();

        var type = (data.DocumentType ?? string.Empty).Trim();
        var code = string.Empty;
        if (!DocumentSeriesRules.DocumentTypes.ContainsKey(type))
        {
            errors.SetError("documentType", AppResponseMessages.Series.ChooseDocumentType, AppResponseCodes.Messages.Series.ChooseDocumentType);
        }
        else
        {
            (code, var error) = DocumentSeriesRules.ValidateCode(type, data.Code);
            if (error is not null)
            {
                errors.SetError("code", error, DocumentSeriesRules.ErrorCode(type, error));
            }
        }

        var last = data.LastNumber ?? 0;
        if (last is < 0 or >= DocumentSeriesRules.MaxNumber)
        {
            errors.SetError("lastNumber", AppResponseMessages.Series.InvalidLastNumber, AppResponseCodes.Messages.Series.InvalidLastNumber);
        }

        if (errors.Count > 0)
        {
            return ApiResponse<DocumentSeriesDetail>.Invalid(errors);
        }

        if (await documentSeriesRepository.GetAsync(type, code, cancellationToken) is not null)
        {
            return ApiResponse<DocumentSeriesDetail>.Conflict(AppResponseMessages.Dynamic.SeriesAlreadyExists(code, DocumentSeriesRules.DocumentTypes[type].ToLowerInvariant()), AppResponseCodes.Messages.Dynamic.SeriesAlreadyExists);
        }

        var series = new DocumentSeries { CompanyId = companyId, DocumentType = type, Code = code, LastNumber = last };
        documentSeriesRepository.Add(series);
        await documentSeriesRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.SeriesCreated, companyId, nameof(DocumentSeries), $"{type}-{code}", new { LastNumber = last }, cancellationToken);

        return ApiResponse<DocumentSeriesDetail>.Ok(Map(series), AppResponseMessages.Operations.SeriesCreated, AppResponseCodes.Messages.Operations.SeriesCreated);
    }

    /// <summary>
    /// Activa o desactiva una serie. Una serie desactivada no se ofrece al emitir, pero sus comprobantes se conservan.
    /// Las series no se borran: su numeración es parte de los registros de SUNAT.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="active">Valor de entrada 'active'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DocumentSeriesDetail>> ChangeStatusAsync(string documentType, string code, bool active, CancellationToken cancellationToken = default)
    {
        var series = await documentSeriesRepository.GetAsync(documentType.Trim(), code.Trim().ToUpperInvariant(), cancellationToken);
        if (series is null)
        {
            return ApiResponse<DocumentSeriesDetail>.NotFound(AppResponseMessages.Series.NotFound, AppResponseCodes.Messages.Series.NotFound);
        }

        series.Active = active;
        await documentSeriesRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.SeriesChangedStatus, series.CompanyId, nameof(DocumentSeries), $"{series.DocumentType}-{series.Code}", new { Active = active }, cancellationToken);

        return ApiResponse<DocumentSeriesDetail>.Ok(Map(series), AppResponseMessages.Operations.SeriesStatusUpdated, AppResponseCodes.Messages.Operations.SeriesStatusUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="s">Valor de entrada 's'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static DocumentSeriesDetail Map(DocumentSeries s)
    {
        return new(
        s.DocumentType,
        DocumentSeriesRules.DocumentTypes.GetValueOrDefault(s.DocumentType, s.DocumentType),
        s.Code,
        s.LastNumber,
        s.LastNumber + 1,
        s.Active);
    }
}