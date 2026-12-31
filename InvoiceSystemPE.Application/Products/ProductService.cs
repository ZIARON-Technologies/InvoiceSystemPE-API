using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Products;

/// <summary>
/// Casos de uso del catálogo de productos y servicios de la empresa.
/// </summary>
public sealed class ProductService(IProductRepository productRepository, ISunatCatalogRepository catalogs, IAuditLog audit) : IProductService
{

    /// <summary>
    /// Define el valor constante MaxSize.
    /// </summary>
    private const int MaxSize = 100;

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="igvAffectationType">Familia de afectación del IGV (10, 20 o 30); vacío: todas.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Page<ProductDetail>>> SearchAsync(string text, bool includeInactive, int page, int size, string igvAffectationType = null, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, MaxSize);
        var (items, total) = await productRepository.SearchAsync(TextHelper.Clean(text), includeInactive, page, size, TextHelper.Clean(igvAffectationType), cancellationToken);
        var sales = await productRepository.SalesAsync([.. items.Select(p => p.Id)], cancellationToken);
        var details = items.Select(p =>
        {
            var (quantity, last) = sales.GetValueOrDefault(p.Id);
            return Map(p) with { Sales = quantity, LastSale = last };
        }).ToList();

        return ApiResponse<Page<ProductDetail>>.Ok(new Page<ProductDetail>(details, total, page, size), AppResponseMessages.Operations.ProductsListed, AppResponseCodes.Messages.Operations.ProductsListed);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetAsync(publicId, cancellationToken);

        return product is null ? ApiResponse<ProductDetail>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound) : ApiResponse<ProductDetail>.Ok(Map(product), AppResponseMessages.Operations.ProductRetrieved, AppResponseCodes.Messages.Operations.ProductRetrieved);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductDetail>> CreateAsync(int companyId, ProductData data, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(data, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponse<ProductDetail>.Invalid(validation.Errors);
        }

        if (await productRepository.ExistsCodeAsync(validation.Code, null, cancellationToken))
        {
            return ApiResponse<ProductDetail>.Conflict(AppResponseMessages.Product.CodeExists, AppResponseCodes.Messages.Product.CodeExists);
        }

        var product = new Product { CompanyId = companyId };
        Apply(product, validation);
        productRepository.Add(product);
        await productRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.CreatedProduct, companyId, nameof(Product), product.PublicId.ToString(), new { product.Code, product.Description }, cancellationToken);

        return ApiResponse<ProductDetail>.Ok(Map(product), AppResponseMessages.Operations.ProductCreated, AppResponseCodes.Messages.Operations.ProductCreated);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductDetail>> UpdateAsync(Guid publicId, ProductData data, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(data, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponse<ProductDetail>.Invalid(validation.Errors);
        }

        var product = await productRepository.GetAsync(publicId, cancellationToken);
        if (product is null)
        {
            return ApiResponse<ProductDetail>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound);
        }

        if (await productRepository.ExistsCodeAsync(validation.Code, product.Id, cancellationToken))
        {
            return ApiResponse<ProductDetail>.Conflict(AppResponseMessages.Product.OtherCodeExists, AppResponseCodes.Messages.Product.OtherCodeExists);
        }

        Apply(product, validation);
        await productRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.UpdatedProduct, product.CompanyId, nameof(Product), product.PublicId.ToString(), new { product.Code, product.Description }, cancellationToken);

        return ApiResponse<ProductDetail>.Ok(Map(product), AppResponseMessages.Operations.ProductUpdated, AppResponseCodes.Messages.Operations.ProductUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="active">Valor de entrada 'active'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductDetail>> ChangeStatusAsync(Guid publicId, bool active, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetAsync(publicId, cancellationToken);
        if (product is null)
        {
            return ApiResponse<ProductDetail>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound);
        }

        product.Active = active;
        await productRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.ChangedStatusProduct, product.CompanyId, nameof(Product), product.PublicId.ToString(), new { product.Code, product.Description, Active = active }, cancellationToken);

        return ApiResponse<ProductDetail>.Ok(Map(product), AppResponseMessages.Operations.ProductStatusUpdated, AppResponseCodes.Messages.Operations.ProductStatusUpdated);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    private async Task<ValidatedProduct> ValidateAsync(ProductData data, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        var errors = new ValidationErrors();
        var code = TextHelper.Clean(data.Code)?.ToUpperInvariant();
        var description = TextHelper.Clean(data.Description);
        var unit = TextHelper.Clean(data.UnitOfMeasure)?.ToUpperInvariant();
        var currency = TextHelper.Clean(data.Currency)?.ToUpperInvariant();
        var affectation = TextHelper.Clean(data.IgvAffectationType);
        var sunatCode = TextHelper.Clean(data.SunatProductCode);

        if (code is null || code.Length > 30 || !code.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.'))
        {
            errors.AddError("code", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        }
        if (description is null || description.Length > 500)
        {
            errors.AddError("description", AppResponseMessages.Product.InvalidDescription, AppResponseCodes.Messages.Product.InvalidDescription);
        }
        if (data.UnitPrice < 0 || data.UnitPrice > 9999999999.999999m)
        {
            errors.AddError("unitPrice", AppResponseMessages.Product.InvalidPrice, AppResponseCodes.Messages.Product.InvalidPrice);
        }
        if (unit is null || !await catalogs.IsValidAsync("03", unit, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errors.AddError("unitOfMeasure", AppResponseMessages.Product.InvalidUnit, AppResponseCodes.Messages.Product.InvalidUnit);
        }
        if (currency is null || !await catalogs.IsValidAsync("02", currency, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errors.AddError("currency", AppResponseMessages.Product.InvalidCurrency, AppResponseCodes.Messages.Product.InvalidCurrency);
        }
        if (affectation is null || !await catalogs.IsValidAsync("07", affectation, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errors.AddError("igvAffectationType", AppResponseMessages.Product.InvalidTaxTreatment, AppResponseCodes.Messages.Product.InvalidTaxTreatment);
        }
        if (sunatCode is not null && (sunatCode.Length != 8 || !sunatCode.All(char.IsDigit)))
        {
            errors.AddError("sunatProductCode", AppResponseMessages.Product.InvalidSunatCode, AppResponseCodes.Messages.Product.InvalidSunatCode);
        }

        return new ValidatedProduct(code, description, unit, data.UnitPrice, currency, affectation, data.IcbperTaxable, sunatCode, errors);
    }

    private sealed record ValidatedProduct(string Code, string Description, string UnitOfMeasure, decimal UnitPrice,
        string Currency, string IgvAffectationType, bool IcbperTaxable, string SunatProductCode,
        IReadOnlyDictionary<string, string> Errors)
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public bool IsValid
        {
            get
            {
                return Errors.Count == 0;
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="product">Valor de entrada 'product'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    private static void Apply(Product product, ValidatedProduct data)
    {
        product.Code = data.Code;
        product.Description = data.Description;
        product.UnitOfMeasure = data.UnitOfMeasure;
        product.UnitPrice = data.UnitPrice;
        product.Currency = data.Currency;
        product.IgvAffectationType = data.IgvAffectationType;
        product.IcbperTaxable = data.IcbperTaxable;
        product.SunatProductCode = data.SunatProductCode;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="product">Valor de entrada 'product'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ProductDetail Map(Product product)
    {
        return new(product.PublicId, product.Code,
        product.Description, product.UnitOfMeasure, product.UnitPrice, product.Currency,
        product.IgvAffectationType, product.IcbperTaxable, product.SunatProductCode, product.Active);
    }
}