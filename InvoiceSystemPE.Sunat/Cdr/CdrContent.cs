using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Sunat.Cdr;

/// <summary>
/// Lo que dice la constancia de recepción (CDR) de SUNAT.
/// </summary>
/// <param name="ResponseCode"><c>cbc:ResponseCode</c>: 0 aceptado; 2000 a 3999 rechazado.</param>
/// <param name="Description"><c>cbc:Description</c>, por ejemplo "La Factura numero F001-1, ha sido aceptada".</param>
/// <param name="Observations">Notas del CDR (<c>cbc:Note</c>) con el formato "código - descripción".</param>
/// <param name="Reference">Serie y número del comprobante al que responde (<c>cbc:ReferenceID</c>).</param>
/// <param name="QrLink">Enlace de consulta que devuelve SUNAT para el QR.</param>
public sealed record CdrContent(int ResponseCode, string Description, IReadOnlyList<SunatObservation> Observations, string Reference, string QrLink = null);