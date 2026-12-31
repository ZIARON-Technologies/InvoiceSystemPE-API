using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Companies;

/// <summary>Logo de la empresa activa: se muestra en el PDF A4 y en el ticket.</summary>
public sealed class LogoCompanyService(ICompanyRepository companyRepository, IFileStorage storage, IAuditLog audit) : ILogoCompanyService
{
    /// <summary>Tamaño máximo del logo (suficiente para una imagen nítida en el PDF).</summary>
    public const int MaxSize = 500 * 1024;

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyLogo>> GetAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<CompanyLogo>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        var content = await ReadAsync(storage, company, cancellationToken);
        var logo = content is null
            ? new CompanyLogo(null)
            : new CompanyLogo(Convert.ToBase64String(content)) { ContentType = ImageType(content) };

        return ApiResponse<CompanyLogo>.Ok(logo, AppResponseMessages.Operations.CompanyLogoRetrieved, AppResponseCodes.Messages.Operations.CompanyLogoRetrieved);
    }

    /// <summary>Guarda (o reemplaza) el logo.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="logo">Imagen PNG o JPG en Base64, de hasta 500 KB.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El logo guardado.</returns>
    public async Task<ApiResponse<CompanyLogo>> SaveAsync(int companyId, CompanyLogo logo, CancellationToken cancellationToken = default)
    {
        byte[] content;
        try
        {
            content = Convert.FromBase64String(logo?.Base64Content ?? string.Empty);
        }
        catch (FormatException)
        {
            content = [];
        }

        var type = ImageType(content);
        if (content.Length == 0 || content.Length > MaxSize || type is null)
        {
            return ApiResponse<CompanyLogo>.Invalid("base64Content", AppResponseMessages.BusinessErrors.Validation139, AppResponseCodes.Messages.BusinessErrors.Validation139);
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<CompanyLogo>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        // Un nombre nuevo por logo: el anterior deja de usarse y los PDF nunca mezclan uno viejo en caché.
        var path = $"{company.Ruc}/logo/logo-{Guid.NewGuid():N}{(type == "image/png" ? ".png" : ".jpg")}";
        await storage.SaveAsync(path, content, cancellationToken);
        company.LogoPath = path;
        await companyRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.UpdatedLogoCompany, companyId, nameof(Company), company.PublicId.ToString(), new { Size = content.Length }, cancellationToken);

        return ApiResponse<CompanyLogo>.Ok(new CompanyLogo(logo.Base64Content) { ContentType = type }, AppResponseMessages.Operations.CompanyLogoUpdated, AppResponseCodes.Messages.Operations.CompanyLogoUpdated);
    }

    /// <summary>Quita el logo: los PDF salen sin él.</summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> al quitarlo.</returns>
    public async Task<ApiResponse<bool>> RemoveAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        if (company.LogoPath is not null)
        {
            company.LogoPath = null;
            await companyRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.UpdatedLogoCompany, companyId, nameof(Company), company.PublicId.ToString(), new { Removed = true }, cancellationToken);
        }

        return ApiResponse<bool>.Ok(true, AppResponseMessages.Operations.CompanyLogoUpdated, AppResponseCodes.Messages.Operations.CompanyLogoUpdated);
    }

    /// <summary>Logo de la empresa para el PDF; <c>null</c> si no tiene o no se puede leer.</summary>
    /// <param name="storage">Almacenamiento de archivos.</param>
    /// <param name="company">Empresa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los bytes de la imagen o <c>null</c>.</returns>
    public static async Task<byte[]> ReadAsync(IFileStorage storage, Company company, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(company?.LogoPath))
        {
            return null;
        }

        var content = await storage.ReadAsync(company.LogoPath, cancellationToken);
        return ImageType(content) is null ? null : content;
    }

    /// <summary>Reconoce PNG y JPG por su firma (no por el nombre del archivo).</summary>
    /// <param name="content">Bytes del archivo.</param>
    /// <returns>"image/png", "image/jpeg" o <c>null</c>.</returns>
    private static string ImageType(byte[] content)
    {
        if (content is null || content.Length < 8)
        {
            return null;
        }

        if (content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47)
        {
            return "image/png";
        }

        return content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF ? "image/jpeg" : null;
    }
}