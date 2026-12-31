using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Empresa emisora (RUC) que pertenece a una cuenta.
/// </summary>
public class Company : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccountId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ruc { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string LegalName { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string TradeName { get; set; }

    // Domicilio fiscal
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Address { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Neighborhood { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Department { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Province { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string District { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ubigeo { get; set; }

    /// <summary>
    /// Código de establecimiento anexo; "0000" es el domicilio fiscal.
    /// </summary>
    public string EstablishmentCode { get; set; } = "0000";

    /// <summary>
    /// Cuenta de detracciones en el Banco de la Nación (se propone al emitir una factura con detracción).
    /// </summary>
    public string DetractionAccount { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string WebSite { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string LogoPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SunatEnvironment Environment { get; set; } = SunatEnvironment.Beta;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SubmissionMode SubmissionMode { get; set; } = SubmissionMode.Sunat;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public PrintFormat PrintFormat { get; set; } = PrintFormat.A4;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool CompleteSettings { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Account Account { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public CompanyCredential Credential { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<CompanyUser> Users { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<DocumentSeries> Series { get; set; } = [];
}