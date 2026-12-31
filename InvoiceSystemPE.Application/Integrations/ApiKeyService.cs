using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Integrations;

/// <summary>
/// Casos de uso de las API keys de la empresa: crear, listar y revocar.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class ApiKeyService(IApiKeyRepository apiKeyRepository, ISecurityRepository securityRepository, ISubscriptionService subscriptions, IPasswordHasher hasher, TimeProvider clock, ICompanyRepository companyRepository, IUserRepository userRepository, ICurrentClient client) : IApiKeyService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<ApiKeyDetail>>> ListAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is null)
        {
            return ApiResponse<IReadOnlyList<ApiKeyDetail>>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        return ApiResponse<IReadOnlyList<ApiKeyDetail>>.Ok([.. (await apiKeyRepository.ListAsync(companyId, cancellationToken)).Select(Map)], AppResponseMessages.EndpointOperations.ApiKeysList, AppResponseCodes.Messages.EndpointOperations.ApiKeysList);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Usuario autenticado que realiza la operación.</param>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<CreatedApiKey>> CreateAsync(int companyId, Guid userPublicId, ApiKeyRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true })
        {
            return ApiResponse<CreatedApiKey>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden003, AppResponseCodes.Messages.BusinessErrors.Forbidden003);
        }

        if (request is null || !Enum.IsDefined(request.Environment))
        {
            return ApiResponse<CreatedApiKey>.Invalid("environment", AppResponseMessages.BusinessErrors.Validation054, AppResponseCodes.Messages.BusinessErrors.Validation054);
        }

        if (!request.AllowsQuery && !request.AllowsIssuance)
        {
            return ApiResponse<CreatedApiKey>.Invalid("permissions", AppResponseMessages.BusinessErrors.Validation055, AppResponseCodes.Messages.BusinessErrors.Validation055);
        }

        var name = TextHelper.Clean(request.Name);
        if (name is null || name.Length > 80)
        {
            return ApiResponse<CreatedApiKey>.Invalid("name", AppResponseMessages.BusinessErrors.Validation056, AppResponseCodes.Messages.BusinessErrors.Validation056);
        }
        if (request.Expires is { } expires && expires <= clock.GetUtcNow().UtcDateTime)
        {
            return ApiResponse<CreatedApiKey>.Invalid("expires", AppResponseMessages.BusinessErrors.Validation057, AppResponseCodes.Messages.BusinessErrors.Validation057);
        }
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<CreatedApiKey>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }
        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<CreatedApiKey>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
            }

            var allowed = await subscriptions.CanUseApiAsync(companyId, cancellationToken);
            if (!allowed.Status)
            {
                return ApiResponse<CreatedApiKey>.Forbidden(allowed.Message, allowed.MessageCode);
            }

            var environment = request.Environment;
            var prefix = Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant();
            var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            var password = $"isp_{(environment == ApiKeyEnvironment.Production ? "live" : "test")}_{prefix}_{secret}";
            var apiKey = new ApiKey { AccountId = accountId, CompanyId = companyId, Name = name, Prefix = prefix, KeyHash = hasher.Generate(password), Environment = environment, Expires = request.Expires, AllowsQuery = request.AllowsQuery, AllowsIssuance = request.AllowsIssuance };
            apiKeyRepository.Add(apiKey);
            apiKeyRepository.Audit(new AuditLog { AccountId = accountId, CompanyId = companyId, UserId = user.Id, Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip, Action = "api-key.created", Entity = "ApiKey", EntityId = apiKey.PublicId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { prefix, environment, apiKey.AllowsQuery, apiKey.AllowsIssuance }), Date = clock.GetUtcNow().UtcDateTime });
            await apiKeyRepository.SaveChangesAsync(cancellationToken);

            return ApiResponse<CreatedApiKey>.Ok(new CreatedApiKey(Map(apiKey), password), AppResponseMessages.EndpointOperations.ApiKeysCreate, AppResponseCodes.Messages.EndpointOperations.ApiKeysCreate);
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Usuario autenticado que realiza la operación.</param>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ApiKeyDetail>> RevokeAsync(int companyId, Guid userPublicId, Guid publicId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is not { Active: true })
        {
            return ApiResponse<ApiKeyDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden003, AppResponseCodes.Messages.BusinessErrors.Forbidden003);
        }

        var apiKey = await apiKeyRepository.GetAsync(companyId, publicId, cancellationToken);
        if (apiKey is null)
        {
            return ApiResponse<ApiKeyDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound013, AppResponseCodes.Messages.BusinessErrors.NotFound013);
        }
        apiKey.Revoked = true;
        apiKeyRepository.Audit(new AuditLog { AccountId = apiKey.AccountId, CompanyId = companyId, UserId = user.Id, Ip = client.Ip is { Length: > 45 } ip ? ip[..45] : client.Ip, ApiKeyId = apiKey.Id, Action = "api-key.revoked", Entity = "ApiKey", EntityId = apiKey.PublicId.ToString(), Detail = $"{{\"prefijo\":\"{apiKey.Prefix}\"}}", Date = clock.GetUtcNow().UtcDateTime });
        await apiKeyRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse<ApiKeyDetail>.Ok(Map(apiKey), AppResponseMessages.EndpointOperations.ApiKeysRevoke, AppResponseCodes.Messages.EndpointOperations.ApiKeysRevoke);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="k">Valor de entrada 'k'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ApiKeyDetail Map(ApiKey k)
    {
        return new(k.PublicId, k.Name, k.Prefix, k.Environment, k.Expires, k.LastUsedAt, k.Revoked, k.CreatedAt, k.AllowsQuery, k.AllowsIssuance);
    }
}