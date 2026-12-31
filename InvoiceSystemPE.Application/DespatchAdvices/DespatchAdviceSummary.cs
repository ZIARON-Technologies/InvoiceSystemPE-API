using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Vista resumida de una GRE.</summary>
/// <param name="PublicId">Identificador público.</param>
/// <param name="Type">Remitente o Transportista.</param>
/// <param name="Series">Serie.</param>
/// <param name="Number">Número.</param>
/// <param name="TransferStartDate">Fecha del traslado.</param>
/// <param name="RecipientName">Destinatario.</param>
/// <param name="Status">Estado en SUNAT.</param>
/// <param name="SunatMessage">Último mensaje de SUNAT.</param>
public sealed record DespatchAdviceSummary(Guid PublicId, DespatchAdviceType Type, string Series, int Number, DateTime TransferStartDate, string RecipientName, DespatchAdviceStatus Status, string SunatMessage);