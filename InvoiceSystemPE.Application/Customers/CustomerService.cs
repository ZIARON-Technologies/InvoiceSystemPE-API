using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Customers;

/// <summary>
/// Clientes de la empresa activa.
/// </summary>
public sealed class CustomerService(ICustomerRepository customerRepository, IDocumentQuery query, IAuditLog audit) : ICustomerService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    public ApiResponse<IReadOnlyList<CatalogOption>> DocumentTypes()
    {
        return ApiResponse<IReadOnlyList<CatalogOption>>.Ok([.. CustomerRules.DocumentTypes.Select(t => new CatalogOption(t.Key, t.Value))], AppResponseMessages.Operations.DocumentTypesListed, AppResponseCodes.Messages.Operations.DocumentTypesListed);
    }


    /// <summary>
    /// Define el valor constante MaxSize.
    /// </summary>
    private const int MaxSize = 100;

    /// <summary>
    /// Define el valor constante NotFound.
    /// </summary>

    /// <summary>
    /// Busca un documento para completar el cliente al emitir: primero entre los clientes de la empresa y, si no
    /// está, en SUNAT (RUC) o RENIEC (DNI). 404 si no se encontró en ninguna parte (el usuario escribe los datos).
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<DocumentQuery>> QueryDocumentAsync(string documentType, string number, CancellationToken cancellationToken = default)
    {
        var type = (documentType ?? string.Empty).Trim();
        if (!CustomerRules.DocumentTypes.ContainsKey(type))
        {
            return ApiResponse<DocumentQuery>.Invalid("documentType", AppResponseMessages.Customer.ChooseDocumentType, AppResponseCodes.Messages.Customer.ChooseDocumentType);
        }

        var (clean, error) = CustomerRules.ValidateDocument(type, number);
        if (error is not null)
        {
            return ApiResponse<DocumentQuery>.Invalid("documentNumber", error, CustomerRules.ErrorCode(error));
        }

        var registered = await customerRepository.GetByDocumentAsync(type, clean, cancellationToken);
        if (registered is not null)
        {
            return ApiResponse<DocumentQuery>.Ok(new DocumentQuery(SourceQuery.Customer, registered.PublicId, type, clean,
                registered.Name, registered.Address, registered.Email, registered.Active ? null : AppResponseMessages.Customer.Inactive), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
        }

        var external = await query.QueryAsync(type, clean, cancellationToken);
        if (external is null)
        {
            return ApiResponse<DocumentQuery>.NotFound(AppResponseMessages.Customer.DocumentNotFound, AppResponseCodes.Messages.Customer.DocumentNotFound);
        }

        return ApiResponse<DocumentQuery>.Ok(new DocumentQuery(type == "6" ? SourceQuery.Sunat : SourceQuery.Reniec, null, type, clean,
            Trim(external.Name, 200), Trim(external.Address, 250), null, Notice(external)), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
    }

    /// <summary>
    /// Un RUC que no está activo o habido puede dar problemas al emitir factura: se avisa, sin bloquear.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Notice(DocumentData data)
    {
        var problems = new List<string>();
        if (data.Status is { } status && !status.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.TaxStatus, status));
        }

        if (data.Condition is { } condition && !condition.Equals("HABIDO", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.TaxCondition, condition));
        }

        return problems.Count == 0 ? null : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.RucWarning, string.Join(" y ", problems));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="longValue">Valor de entrada 'longValue'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Trim(string text, int longValue)
    {
        return text is null || text.Length <= longValue ? text : text[..longValue];
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Page<CustomerDetail>>> SearchAsync(string text, bool includeInactive, int page, int size, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, MaxSize);
        var (items, total) = await customerRepository.SearchAsync(TextHelper.Clean(text), includeInactive, page, size, cancellationToken);

        return ApiResponse<Page<CustomerDetail>>.Ok(new Page<CustomerDetail>([.. items.Select(Map)], total, page, size), AppResponseMessages.Operations.CustomersListed, AppResponseCodes.Messages.Operations.CustomersListed);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CustomerDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetAsync(publicId, cancellationToken);

        return customer is null ? ApiResponse<CustomerDetail>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound) : ApiResponse<CustomerDetail>.Ok(Map(customer), AppResponseMessages.Operations.CustomerRetrieved, AppResponseCodes.Messages.Operations.CustomerRetrieved);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CustomerDetail>> CreateAsync(int companyId, CustomerData data, CancellationToken cancellationToken = default)
    {
        var (validItems, errors) = Validate(data);
        if (errors.Count > 0)
        {
            return ApiResponse<CustomerDetail>.Invalid(errors);
        }

        if (await customerRepository.ExistsDocumentAsync(validItems.DocumentType, validItems.DocumentNumber, null, cancellationToken))
        {
            return ApiResponse<CustomerDetail>.Conflict(AppResponseMessages.Customer.DocumentExists, AppResponseCodes.Messages.Customer.DocumentExists);
        }

        var customer = new Customer { CompanyId = companyId };
        Apply(customer, validItems);
        customerRepository.Add(customer);
        await customerRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.CreatedCustomer, companyId, nameof(Customer), customer.PublicId.ToString(), Summary(customer), cancellationToken);

        return ApiResponse<CustomerDetail>.Ok(Map(customer), AppResponseMessages.Operations.CustomerCreated, AppResponseCodes.Messages.Operations.CustomerCreated);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CustomerDetail>> UpdateAsync(Guid publicId, CustomerData data, CancellationToken cancellationToken = default)
    {
        var (validItems, errors) = Validate(data);
        if (errors.Count > 0)
        {
            return ApiResponse<CustomerDetail>.Invalid(errors);
        }

        var customer = await customerRepository.GetAsync(publicId, cancellationToken);
        if (customer is null)
        {
            return ApiResponse<CustomerDetail>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        }

        if (await customerRepository.ExistsDocumentAsync(validItems.DocumentType, validItems.DocumentNumber, customer.Id, cancellationToken))
        {
            return ApiResponse<CustomerDetail>.Conflict(AppResponseMessages.Customer.OtherDocumentExists, AppResponseCodes.Messages.Customer.OtherDocumentExists);
        }

        Apply(customer, validItems);
        await customerRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.UpdatedCustomer, customer.CompanyId, nameof(Customer), customer.PublicId.ToString(), Summary(customer), cancellationToken);

        return ApiResponse<CustomerDetail>.Ok(Map(customer), AppResponseMessages.Operations.CustomerUpdated, AppResponseCodes.Messages.Operations.CustomerUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="active">Valor de entrada 'active'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CustomerDetail>> ChangeStatusAsync(Guid publicId, bool active, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetAsync(publicId, cancellationToken);
        if (customer is null)
        {
            return ApiResponse<CustomerDetail>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        }

        customer.Active = active;
        await customerRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.ChangedStatusCustomer, customer.CompanyId, nameof(Customer), customer.PublicId.ToString(), new { customer.Name, customer.DocumentNumber, Active = active }, cancellationToken);

        return ApiResponse<CustomerDetail>.Ok(Map(customer), AppResponseMessages.Operations.CustomerStatusUpdated, AppResponseCodes.Messages.Operations.CustomerStatusUpdated);
    }

    /// <summary>Lo que se guarda en la actividad: a quién se refiere, sin más datos personales.</summary>
    /// <param name="customer">Cliente.</param>
    /// <returns>Nombre y documento.</returns>
    private static object Summary(Customer customer)
    {
        return new { customer.Name, customer.DocumentNumber };
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (ValidData Data, ValidationErrors Errors) Validate(CustomerData data)
    {
        var errors = new ValidationErrors();
        var type = (data.DocumentType ?? string.Empty).Trim();
        var number = string.Empty;
        if (!CustomerRules.DocumentTypes.ContainsKey(type))
        {
            errors.SetError("documentType", AppResponseMessages.Customer.ChooseDocumentType, AppResponseCodes.Messages.Customer.ChooseDocumentType);
        }
        else
        {
            (number, var error) = CustomerRules.ValidateDocument(type, data.DocumentNumber);
            if (error is not null)
            {
                errors.SetError("documentNumber", error, CustomerRules.ErrorCode(error));
            }
        }

        var name = TextHelper.Clean(data.Name);
        if (name is null)
        {
            errors.SetError("name", type == Common.Catalogs.IdentityDocumentType.Ruc ? AppResponseMessages.Customer.BusinessNameRequired : AppResponseMessages.Customer.FullNameRequired,
                type == Common.Catalogs.IdentityDocumentType.Ruc ? AppResponseCodes.Messages.Customer.BusinessNameRequired : AppResponseCodes.Messages.Customer.FullNameRequired);
        }
        else
        {
            if (name.Length > 200)
            {
                errors.SetError("name", AppResponseMessages.Customer.Maximum200Characters, AppResponseCodes.Messages.Customer.Maximum200Characters);
            }
        }
        var address = TextHelper.Clean(data.Address);
        if (address is { Length: > 250 })
        {
            errors.SetError("address", AppResponseMessages.Customer.Maximum250Characters, AppResponseCodes.Messages.Customer.Maximum250Characters);
        }

        var email = TextHelper.Clean(data.Email)?.ToLowerInvariant();
        if (email is not null && !AccountRules.IsValidEmail(email))
        {
            errors.SetError("email", AppResponseMessages.Customer.InvalidEmail, AppResponseCodes.Messages.Customer.InvalidEmail);
        }

        var phone = TextHelper.Clean(data.Phone);
        if (phone is not null && !TextHelper.IsValidPhone(phone))
        {
            errors.SetError("phone", AppResponseMessages.Customer.InvalidPhone, AppResponseCodes.Messages.Customer.InvalidPhone);
        }

        return (new ValidData(type, number, name ?? string.Empty, address, email, phone), errors);
    }

    private sealed record ValidData(string DocumentType, string DocumentNumber, string Name, string Address, string Email, string Phone);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="customer">Datos del cliente que realiza la solicitud.</param>
    /// <param name="d">Valor de entrada 'd'.</param>
    private static void Apply(Customer customer, ValidData d)
    {
        customer.IdentityDocumentType = d.DocumentType;
        customer.DocumentNumber = d.DocumentNumber;
        customer.Name = d.Name;
        customer.Address = d.Address;
        customer.Email = d.Email;
        customer.Phone = d.Phone;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CustomerDetail Map(Customer c)
    {
        return new(c.PublicId, c.IdentityDocumentType, c.DocumentNumber, c.Name, c.Address, c.Email, c.Phone, c.Active);
    }
}