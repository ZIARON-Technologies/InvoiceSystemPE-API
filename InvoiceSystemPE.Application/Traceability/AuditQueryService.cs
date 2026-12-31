using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Traceability;

namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Consulta administrativa de la auditoría y de los eventos técnicos. Toda consulta queda auditada.</summary>
public sealed class AuditQueryService(IAuditQueryRepository auditQueryRepository, IAuditLog audit, TimeProvider clock) : IAuditQueryService
{
    /// <summary>Rango máximo de una consulta, para no recorrer la tabla completa.</summary>
    public const int MaxDays = 93;

    private const string DateField = "from";
    private const string PageField = "pageNumber";

    /// <summary>Auditoría de toda la plataforma (personal con permiso de plataforma y MFA).</summary>
    /// <param name="query">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    public async Task<ApiResponse<PageQuery<AuditLogEntry>>> ListPlatformAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        var errors = ValidateCommon(query.Action, query.Result, query.Correlation, query.PageNumber, query.Size);
        var (from, until) = Range(query.From, query.Until, errors);
        if (errors.Count > 0)
        {
            return ApiResponse<PageQuery<AuditLogEntry>>.Invalid(errors);
        }

        int? accountId = null;
        int? companyId = null;
        int? userId = null;
        if (query.AccountId is { } account)
        {
            accountId = await auditQueryRepository.AccountIdAsync(account, cancellationToken) ?? -1;
        }

        if (query.CompanyId is { } company)
        {
            companyId = await auditQueryRepository.CompanyIdAsync(company, cancellationToken) ?? -1;
        }

        if (query.UserId is { } user)
        {
            userId = await auditQueryRepository.UserIdAsync(user, cancellationToken) ?? -1;
        }

        var filter = new AuditFilter(accountId, companyId, userId, Clear(query.Action), Clear(query.Result), from, until, Clear(query.Correlation), query.PageNumber, query.Size);
        var page = await auditQueryRepository.ListAuditAsync(filter, cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.QueriedAudit, null, nameof(AuditLog), null, FilterSummary(query, from, until), cancellationToken);

        return ApiResponse<PageQuery<AuditLogEntry>>.Ok(page, AppResponseMessages.EndpointOperations.PlatformAuditAudit, AppResponseCodes.Messages.EndpointOperations.PlatformAuditAudit);
    }

    /// <summary>Auditoría de la empresa activa (administradores de la empresa); nunca ve otras empresas.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="query">Filtros (se ignoran cuenta y empresa).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    public async Task<ApiResponse<PageQuery<AuditLogEntry>>> ListCompanyAsync(int companyId, AuditQuery query, CancellationToken cancellationToken = default)
    {
        var errors = ValidateCommon(query.Action, query.Result, query.Correlation, query.PageNumber, query.Size);
        var (from, until) = Range(query.From, query.Until, errors);
        if (errors.Count > 0)
        {
            return ApiResponse<PageQuery<AuditLogEntry>>.Invalid(errors);
        }

        int? userId = null;
        if (query.UserId is { } user)
        {
            userId = await auditQueryRepository.UserIdAsync(user, cancellationToken) ?? -1;
        }

        // La empresa sale siempre del token: aunque el cliente envíe otra cuenta o empresa, se ignoran.
        var filter = new AuditFilter(null, companyId, userId, Clear(query.Action), Clear(query.Result), from, until, Clear(query.Correlation), query.PageNumber, query.Size);
        var page = await auditQueryRepository.ListAuditAsync(filter, cancellationToken);
        var withoutIp = page.Items.Select(r => r with { Ip = null }).ToList();
        await audit.RegisterOperationAsync(AuditActions.QueriedCompanyAudit, companyId, nameof(AuditLog), null, FilterSummary(query with { AccountId = null, CompanyId = null }, from, until), cancellationToken);

        return ApiResponse<PageQuery<AuditLogEntry>>.Ok(page with { Items = withoutIp }, AppResponseMessages.EndpointOperations.AuditCompanyList, AppResponseCodes.Messages.EndpointOperations.AuditCompanyList);
    }

    /// <summary>Eventos técnicos de la plataforma.</summary>
    /// <param name="query">Filtros.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>La página pedida.</returns>
    public async Task<ApiResponse<PageQuery<TechnicalEventDetail>>> ListEventsAsync(TechnicalEventQuery query, CancellationToken cancellationToken = default)
    {
        var errors = ValidateCommon(null, null, query.Correlation, query.PageNumber, query.Size);
        if (Clear(query.Source) is { } source && !TechnicalEvents.Sources.Contains(source))
        {
            errors.SetError("source", AppResponseMessages.ValidationDetails.ChooseOrigin(string.Join(", ", TechnicalEvents.Sources)), AppResponseCodes.Messages.ValidationDetails.ChooseOrigin);
        }

        if (Clear(query.Type) is { } type && !TechnicalEvents.Types.Contains(type))
        {
            errors.SetError("type", AppResponseMessages.ValidationDetails.ChooseType(string.Join(", ", TechnicalEvents.Types)), AppResponseCodes.Messages.ValidationDetails.ChooseType);
        }

        var (from, until) = Range(query.From, query.Until, errors);
        if (errors.Count > 0)
        {
            return ApiResponse<PageQuery<TechnicalEventDetail>>.Invalid(errors);
        }

        var filter = new TechnicalEventFilter(Clear(query.Source), Clear(query.Type), from, until, Clear(query.Correlation), query.PageNumber, query.Size);
        var page = await auditQueryRepository.ListEventsAsync(filter, cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.QueriedTechnicalEvents, null, nameof(TechnicalEvent), null,
            new { query.Source, query.Type, from, until, query.Correlation, query.PageNumber, query.Size }, cancellationToken);

        var items = page.Items.Select(e => new TechnicalEventDetail(e.Date, e.Source, e.Type, e.Path, e.Method, e.Code, e.DurationMs, e.Message, e.Detail, e.Correlation, e.UserPublicId, e.CompanyPublicId)).ToList();
        return ApiResponse<PageQuery<TechnicalEventDetail>>.Ok(new PageQuery<TechnicalEventDetail>(items, page.PageNumber, page.Size, page.NextHas), AppResponseMessages.EndpointOperations.PlatformAuditTechnicalEvents, AppResponseCodes.Messages.EndpointOperations.PlatformAuditTechnicalEvents);
    }

    /// <summary>
    /// Valida los filtros comunes.
    /// </summary>
    /// <param name="action">Prefijo de acción.</param>
    /// <param name="result">Resultado.</param>
    /// <param name="correlation">Seguimiento.</param>
    /// <param name="pageNumber">Página.</param>
    /// <param name="size">Tamaño de página.</param>
    /// <returns>Errores por campo.</returns>
#pragma warning disable S3776
    private static ValidationErrors ValidateCommon(string action, string result, string correlation, int pageNumber, int size)
#pragma warning restore S3776
    {
        var errors = new ValidationErrors();
        if (Clear(action) is { } a && (a.Length > 80 || !a.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '-')))
        {
            errors.SetError("action", AppResponseMessages.BusinessErrors.Validation133, AppResponseCodes.Messages.BusinessErrors.Validation133);
        }

        if (Clear(result) is { } r && !AuditResults.All.Contains(r))
        {
            errors.SetError("result", AppResponseMessages.ValidationDetails.ChooseResult(string.Join(", ", AuditResults.All)), AppResponseCodes.Messages.ValidationDetails.ChooseResult);
        }

        if (Clear(correlation) is { } c2 && (c2.Length > 64 || !c2.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or ':' or '.' or '|')))
        {
            errors.SetError("correlation", AppResponseMessages.BusinessErrors.Validation134, AppResponseCodes.Messages.BusinessErrors.Validation134);
        }

        if (pageNumber < 1 || pageNumber > 10_000)
        {
            errors.SetError(PageField, AppResponseMessages.BusinessErrors.Validation135, AppResponseCodes.Messages.BusinessErrors.Validation135);
        }

        if (size is < 1 or > 100)
        {
            errors.SetError("size", AppResponseMessages.BusinessErrors.Validation136, AppResponseCodes.Messages.BusinessErrors.Validation136);
        }

        return errors;
    }

    /// <summary>
    /// Rango de fechas: por defecto los últimos 7 días; como máximo <see cref="MaxDays"/> días.
    /// </summary>
    /// <param name="from">Desde (UTC) pedido.</param>
    /// <param name="until">Hasta (UTC) pedido.</param>
    /// <param name="errors">Errores por campo.</param>
    /// <returns>El rango a consultar.</returns>
    private (DateTime From, DateTime Until) Range(DateTime? from, DateTime? until, ValidationErrors errors)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var end = until ?? now;
        var start = from ?? end.AddDays(-7);
        if (start >= end)
        {
            errors.SetError(DateField, AppResponseMessages.BusinessErrors.Validation137, AppResponseCodes.Messages.BusinessErrors.Validation137);
        }
        else if (end - start > TimeSpan.FromDays(MaxDays))
        {
            errors.SetError(DateField, AppResponseMessages.Dynamic.MaximumDays(MaxDays), AppResponseCodes.Messages.Dynamic.MaximumDays);
        }

        return (start, end);
    }

    /// <summary>
    /// Resumen de los filtros para auditar la consulta.
    /// </summary>
    /// <param name="query">Filtros.</param>
    /// <param name="from">Desde efectivo.</param>
    /// <param name="until">Hasta efectivo.</param>
    /// <returns>Objeto con los filtros.</returns>
    private static object FilterSummary(AuditQuery query, DateTime from, DateTime until)
    {
        return new { query.AccountId, query.CompanyId, query.UserId, query.Action, query.Result, from, until, query.Correlation, query.PageNumber, query.Size };
    }

    /// <summary>
    /// Quita espacios; vacío pasa a null.
    /// </summary>
    /// <param name="text">Texto.</param>
    /// <returns>El texto limpio o null.</returns>
    private static string Clear(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}