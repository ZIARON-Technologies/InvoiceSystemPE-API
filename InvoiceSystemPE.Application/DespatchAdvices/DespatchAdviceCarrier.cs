namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Transportista cuando el transporte es público.</summary>
/// <param name="Ruc">RUC del transportista.</param>
/// <param name="LegalName">Razón social del transportista.</param>
/// <param name="MtcRecord">Número de registro MTC (opcional; SUNAT lo observa si falta).</param>
public sealed record DespatchAdviceCarrier(string Ruc, string LegalName, string MtcRecord);