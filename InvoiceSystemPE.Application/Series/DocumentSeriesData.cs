namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Datos para crear una serie.
/// </summary>
/// <param name="DocumentType">Catálogo 01: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
/// <param name="Code">Código de 4 caracteres (F001, B001…).</param>
/// <param name="LastNumber">
/// Último número ya usado con esta serie en otro sistema (0 si es nueva). El primer comprobante tomará el siguiente.
/// </param>
public sealed record DocumentSeriesData(string DocumentType, string Code, int? LastNumber);