using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comunicación de baja (anulación) de comprobantes.
/// </summary>
public class VoidingCommunication : AuditableEntity, ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    /// <summary>
    /// Identificador SUNAT: RA-AAAAMMDD-n.
    /// </summary>
    public string Identifier { get; set; }

    /// <summary>
    /// Fecha de emisión de los comprobantes incluidos.
    /// </summary>
    public DateOnly ReferenceDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateOnly GenerationDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Ticket que devuelve SUNAT para consultar el resultado.
    /// </summary>
    public string Ticket { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public BatchSubmissionStatus Status { get; set; } = BatchSubmissionStatus.Generated;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatMessage { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string XmlPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CdrPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? SubmissionDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ResponseDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AttemptQuery { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<VoidingCommunicationLine> Details { get; set; } = [];
}