using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using System.Globalization;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>
/// Archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (RVIE) del SIRE, según el
/// Anexo N.º 3 de la R.S. 112-2021/SUNAT: texto plano UTF-8, un comprobante por línea y los campos 1 a 33 separados
/// por "|". Los campos 34 a 40 los completa SUNAT y los de libre utilización no se envían.
/// </summary>
public static class SireSaleRecord
{
    /// <summary>
    /// Código del libro: Registro de Ventas e Ingresos.
    /// </summary>
    public const string BookCode = "140400";

    /// <summary>
    /// Oportunidad: el archivo reemplaza la propuesta.
    /// </summary>
    public const string ReplacementOpportunity = "02";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>
    /// Estados que se anotan: los comprobantes aceptados por SUNAT y los anulados (estos, con importes en cero).
    /// </summary>
    /// <param name="status">Estado del comprobante.</param>
    /// <returns>True si el comprobante va en el registro.</returns>
    public static bool Records(DocumentStatus status)
    {
        return status is DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations or DocumentStatus.Voided;
    }

    /// <summary>
    /// Nombre del archivo: LE + RUC + AAAAMM00 + 140400 + 02 + operación (1) + contenido (1 con datos, 0 sin datos)
    /// + moneda (1 soles) + generado por el SIRE (2).
    /// </summary>
    /// <param name="ruc">RUC del generador.</param>
    /// <param name="period">Cualquier día del mes del registro.</param>
    /// <param name="withData">Si el archivo tiene comprobantes.</param>
    /// <returns>Nombre con extensión .txt.</returns>
    public static string FileName(string ruc, DateOnly period, bool withData)
    {
        return $"LE{ruc}{period:yyyyMM}00{BookCode}{ReplacementOpportunity}1{(withData ? '1' : '0')}12.txt";
    }

    /// <summary>
    /// Genera el contenido del archivo.
    /// </summary>
    /// <param name="ruc">RUC del generador.</param>
    /// <param name="legalName">Razón social del generador.</param>
    /// <param name="period">Cualquier día del mes del registro.</param>
    /// <param name="rows">Comprobantes del período (se anotan solo los aceptados y los anulados).</param>
    /// <returns>Texto del archivo.</returns>
    public static string Generate(string ruc, string legalName, DateOnly period, IEnumerable<SaleRecordRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var content = new StringBuilder();
        foreach (var row in rows.Where(f => Records(f.Status)))
        {
            content.Append(Line(ruc, legalName, period, row)).Append("\r\n");
        }

        return content.ToString();
    }

    private static string Line(string ruc, string legalName, DateOnly period, SaleRecordRow f)
    {
        var voided = f.Status == DocumentStatus.Voided;
        var sign = f.DocumentType == DocumentType.CreditNote ? -1m : 1m;
        var isNote = f.DocumentType is DocumentType.CreditNote or DocumentType.DebitNote;
        var withoutCustomer = f.CustomerDocumentType == IdentityDocumentType.WithoutDocument;
        string Amount(decimal value) => voided ? "0.00" : (value * sign).ToString("0.00", Culture);

        string[] fields =
        [
            ruc,                                                                    // 1 RUC
            Text(legalName),                                                     // 2 Razón social
            period.ToString("yyyyMM", Culture),                                    // 3 Periodo
            string.Empty,                                                           // 4 CAR (lo asigna SUNAT)
            f.IssueDate.ToString("dd/MM/yyyy", Culture),                         // 5 Fecha de emisión
            string.Empty,                                                           // 6 Vencimiento (solo tipo 14)
            f.DocumentType,                                                        // 7 Tipo de comprobante
            f.Series,                                                                // 8 Serie
            f.Number.ToString(Culture),                                             // 9 Número
            string.Empty,                                                           // 10 Número final (rangos)
            withoutCustomer ? string.Empty : f.CustomerDocumentType,                     // 11 Tipo de documento del cliente
            withoutCustomer ? string.Empty : f.CustomerDocumentNumber,                   // 12 Documento del cliente
            withoutCustomer ? string.Empty : Text(f.CustomerName),                     // 13 Cliente
            Amount(f.Export),                                                 // 14 Exportación
            Amount(f.TaxableBase),                                                 // 15 Base imponible gravada
            "0.00",                                                                 // 16 Descuento de la base
            Amount(f.Igv),                                                         // 17 IGV
            "0.00",                                                                 // 18 Descuento del IGV
            Amount(f.Exempt),                                                   // 19 Exonerado
            Amount(f.Nontaxable),                                                    // 20 Inafecto
            "0.00",                                                                 // 21 ISC
            "0.00",                                                                 // 22 Base IVAP
            "0.00",                                                                 // 23 IVAP
            Amount(f.Icbper),                                                      // 24 ICBPER
            "0.00",                                                                 // 25 Otros tributos
            Amount(f.Total),                                                       // 26 Importe total
            f.Currency,                                                               // 27 Moneda
            f.Currency == Currency.Soles || f.ExchangeRate is null ? string.Empty : f.ExchangeRate.Value.ToString("0.000", Culture), // 28 Tipo de cambio
            isNote && f.DateModified is { } date ? date.ToString("dd/MM/yyyy", Culture) : string.Empty, // 29 Fecha del modificado
            isNote ? f.TypeModified ?? string.Empty : string.Empty,               // 30 Tipo del modificado
            isNote ? f.ModifiedSeries ?? string.Empty : string.Empty,              // 31 Serie del modificado
            isNote ? f.NumberModified?.ToString(Culture) ?? string.Empty : string.Empty, // 32 Número del modificado
            string.Empty                                                            // 33 Contrato (consorcios)
        ];

        return string.Join('|', fields) + "|";
    }

    private static string Text(string value)
    {
        return (value ?? string.Empty).Replace('|', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}