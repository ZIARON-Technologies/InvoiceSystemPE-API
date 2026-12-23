using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace InvoiceSystemPE.Documents.Comprobantes;

/// <summary>
/// Representación impresa A4 o ticket de un comprobante electrónico.
/// </summary>
public sealed class GeneradorPdfComprobante : IGeneradorPdfComprobante
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato)
#pragma warning restore S3776
    {
        return Document.Create(documento => documento.Page(pagina =>
        {
            if (formato == FormatoPdfComprobante.Ticket)
            {
                pagina.ContinuousSize(80, Unit.Millimetre);
                pagina.Margin(3, Unit.Millimetre);
            }
            else
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(12, Unit.Millimetre);
            }

            pagina.DefaultTextStyle(x => x.FontSize(formato == FormatoPdfComprobante.Ticket ? 8 : 10));
            pagina.Content().Column(columna =>
            {
                columna.Spacing(4);
                columna.Item().AlignCenter().Text(empresa.RazonSocial).Bold();
                columna.Item().AlignCenter().Text($"RUC {empresa.Ruc}");
                columna.Item().AlignCenter().Text($"{Nombre(comprobante.TipoDocumento)} {comprobante.Serie}-{comprobante.Numero:00000000}").Bold();
                columna.Item().LineHorizontal(0.5f);
                columna.Item().Text($"Cliente: {comprobante.ClienteNombre}");
                columna.Item().Text($"Documento: {comprobante.ClienteTipoDocumento} {comprobante.ClienteNumeroDocumento}");
                columna.Item().Text($"Fecha: {comprobante.FechaEmision.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}");
                columna.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(columnas => { columnas.RelativeColumn(5); columnas.RelativeColumn(1); columnas.RelativeColumn(2); });
                    tabla.Header(cabecera =>
                    {
                        cabecera.Cell().Text(AppResponseMessages.DocumentLabels.Description).Bold();
                        cabecera.Cell().AlignRight().Text(AppResponseMessages.DocumentLabels.QuantityShort).Bold();
                        cabecera.Cell().AlignRight().Text(AppResponseMessages.DocumentLabels.Total).Bold();
                    });
                    foreach (var item in comprobante.Items.OrderBy(x => x.Orden))
                    {
                        tabla.Cell().Text(item.Descripcion);
                        tabla.Cell().AlignRight().Text(item.Cantidad.ToString("0.##", CultureInfo.InvariantCulture));
                        tabla.Cell().AlignRight().Text(item.Total.ToString("0.00", CultureInfo.InvariantCulture));
                    }
                });
                if (comprobante.TotalExportacion > 0)
                {
                    columna.Item().AlignRight().Text($"Exportación: {comprobante.Moneda} {comprobante.TotalExportacion:0.00}");
                }

                columna.Item().AlignRight().Text($"IGV: {comprobante.Moneda} {comprobante.TotalIgv:0.00}");
                if (comprobante.TotalAnticipos > 0)
                {
                    columna.Item().AlignRight().Text($"Precio de venta: {comprobante.Moneda} {comprobante.TotalPrecioVenta:0.00}");
                    columna.Item().AlignRight().Text($"Anticipos: -{comprobante.Moneda} {comprobante.TotalAnticipos:0.00}");
                }

                columna.Item().AlignRight().Text($"TOTAL: {comprobante.Moneda} {comprobante.Total:0.00}").Bold();
                columna.Item().Text(comprobante.MontoEnLetras);
                foreach (var linea in Operaciones(comprobante))
                {
                    columna.Item().Text(linea).FontSize(formato == FormatoPdfComprobante.Ticket ? 7 : 8);
                }

                columna.Item().AlignCenter().Width(formato == FormatoPdfComprobante.Ticket ? 110 : 130).Image(Qr(comprobante, empresa));
                columna.Item().PaddingTop(4).Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Hash, comprobante.CodigoHash ?? AppResponseMessages.DocumentLabels.Pending)).FontSize(7);
                columna.Item().AlignCenter().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.PrintedDocument, Nombre(comprobante.TipoDocumento))).FontSize(7);
            });
        })).GeneratePdf();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Nombre(string tipo)
    {
        return tipo switch
        {
            "01" => AppResponseMessages.DocumentLabels.Invoice,
            "03" => AppResponseMessages.DocumentLabels.Receipt,
            "07" => AppResponseMessages.DocumentLabels.CreditNote,
            "08" => AppResponseMessages.DocumentLabels.DebitNote,
            _ => AppResponseMessages.DocumentLabels.ElectronicDocument
        };
    }

    /// <summary>
    /// Leyendas de las operaciones tributarias del comprobante: anticipo, anticipos deducidos, exportación,
    /// detracción, percepción y retención.
    /// </summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>Líneas a imprimir.</returns>
    private static IEnumerable<string> Operaciones(Comprobante c)
    {
        if (c.EsAnticipo)
        {
            yield return AppResponseMessages.DocumentNotices.AdvanceReceipt;
        }

        foreach (var anticipo in c.Anticipos.OrderBy(a => a.Orden))
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.AdvanceDeducted, anticipo.SerieNumero, anticipo.FechaPago.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), c.Moneda, anticipo.Total);
        }

        if (c.TotalExportacion > 0)
        {
            yield return AppResponseMessages.DocumentNotices.ExportExempt;
        }

        if (c.TipoCambio is > 0 && c.Moneda != Moneda.Soles)
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.ExchangeRate, c.TipoCambio.Value.ToString("0.000", CultureInfo.InvariantCulture));
        }

        if (c.DetraccionCodigo is not null)
        {
            yield return AppResponseMessages.DocumentNotices.DetractionNotice;
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.DetractionDetails, c.DetraccionCodigo, c.DetraccionPorcentaje, c.DetraccionMonto, c.DetraccionCuenta);
        }

        if (c.PercepcionCodigo is not null)
        {
            yield return AppResponseMessages.DocumentNotices.PerceptionNotice;
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.PerceptionDetails, c.PercepcionPorcentaje, c.PercepcionMonto, c.PercepcionTotal);
        }

        if (c.RetencionMonto is > 0)
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.RetentionDetails, c.RetencionPorcentaje, c.Moneda, c.RetencionMonto, c.RetencionBase);
        }
    }

    /// <summary>
    /// Formato QR de SUNAT: RUC|tipo|serie|número|IGV|total|fecha|tipoDocCliente|docCliente|hash|.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static byte[] Qr(Comprobante comprobante, Empresa empresa)
    {
        var contenido = string.Join('|', empresa.Ruc, comprobante.TipoDocumento, comprobante.Serie,
            comprobante.Numero.ToString(CultureInfo.InvariantCulture), comprobante.TotalIgv.ToString("0.00", CultureInfo.InvariantCulture),
            comprobante.Total.ToString("0.00", CultureInfo.InvariantCulture), comprobante.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            comprobante.ClienteTipoDocumento, comprobante.ClienteNumeroDocumento, comprobante.CodigoHash ?? string.Empty) + "|";
        using var datos = QRCodeGenerator.GenerateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);

        return new PngByteQRCode(datos).GetGraphic(8);
    }
}