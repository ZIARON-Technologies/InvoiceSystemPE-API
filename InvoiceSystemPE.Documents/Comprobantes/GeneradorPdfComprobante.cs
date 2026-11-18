using System.Globalization;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

using QRCoder;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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
    public byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato)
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
                        cabecera.Cell().Text("Descripción").Bold();
                        cabecera.Cell().AlignRight().Text("Cant.").Bold();
                        cabecera.Cell().AlignRight().Text("Total").Bold();
                    });
                    foreach (var item in comprobante.Items.OrderBy(x => x.Orden))
                    {
                        tabla.Cell().Text(item.Descripcion);
                        tabla.Cell().AlignRight().Text(item.Cantidad.ToString("0.##", CultureInfo.InvariantCulture));
                        tabla.Cell().AlignRight().Text(item.Total.ToString("0.00", CultureInfo.InvariantCulture));
                    }
                });
                columna.Item().AlignRight().Text($"IGV: {comprobante.Moneda} {comprobante.TotalIgv:0.00}");
                columna.Item().AlignRight().Text($"TOTAL: {comprobante.Moneda} {comprobante.Total:0.00}").Bold();
                columna.Item().Text(comprobante.MontoEnLetras);
                columna.Item().AlignCenter().Width(formato == FormatoPdfComprobante.Ticket ? 110 : 130).Image(Qr(comprobante, empresa));
                columna.Item().PaddingTop(4).Text($"Hash: {comprobante.CodigoHash ?? "Pendiente"}").FontSize(7);
                columna.Item().AlignCenter().Text($"Representación impresa de la {Nombre(comprobante.TipoDocumento)}").FontSize(7);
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
            "01" => "Factura electrónica",
            "03" => "Boleta electrónica",
            "07" => "Nota de crédito electrónica",
            "08" => "Nota de débito electrónica",
            _ => "Comprobante electrónico"
        };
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