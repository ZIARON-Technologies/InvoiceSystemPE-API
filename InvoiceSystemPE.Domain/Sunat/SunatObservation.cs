namespace InvoiceSystemPE.Domain.Sunat;

/// <summary>
/// Una observación del CDR: el comprobante es válido, pero SUNAT advierte algo.
/// </summary>
/// <param name="Code">Código de SUNAT (4000 en adelante).</param>
/// <param name="Message">Descripción de SUNAT.</param>
public sealed record SunatObservation(string Code, string Message);