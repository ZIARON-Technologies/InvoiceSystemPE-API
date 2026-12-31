using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using Document = InvoiceSystemPE.Domain.Entities.Document;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Documents.Documents;

/// <summary>
/// Representación impresa A4 o ticket de 80 mm de un comprobante electrónico. Las dos llevan lo mismo (emisor, cliente,
/// ítems, totales, monto en letras, QR, hash y leyenda), con el diseño de cada formato.
/// </summary>
public sealed class DocumentPdfGenerator : IDocumentPdfGenerator
{
    /// <summary>Color de los bordes y separadores.</summary>
    private static readonly Color Line = Colors.Grey.Lighten1;

    /// <summary>Fondo de la cabecera de la tabla y del recuadro del número.</summary>
    private static readonly Color Background = Colors.Grey.Lighten4;

    /// <summary>Color del texto secundario.</summary>
    private static readonly Color Soft = Colors.Grey.Darken2;

    /// <summary>
    /// Genera un PDF A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="format">Valor de entrada 'format'.</param>
    /// <param name="logo">Logo de la empresa (PNG o JPG); <c>null</c> si no tiene.</param>
    /// <returns>El resultado de la operación.</returns>
    public byte[] Generate(Document document, Company company, DocumentPdfFormat format, byte[] logo = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(company);
        var ticket = format == DocumentPdfFormat.Ticket;

        return QuestPDF.Fluent.Document.Create(container => container.Page(page =>
        {
            if (ticket)
            {
                page.ContinuousSize(80, Unit.Millimetre);
                page.Margin(4, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontSize(8));
                page.Content().Element(c => Ticket(c, document, company, logo));
            }
            else
            {
                page.Size(PageSizes.A4);
                page.Margin(14, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontSize(9.5f));
                page.Content().Element(c => A4(c, document, company, logo));
            }
        })).GeneratePdf();
    }

    /// <summary>Formato A4: emisor a la izquierda y recuadro con RUC, tipo y número a la derecha.</summary>
    /// <param name="container">Contenido de la página.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="company">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
#pragma warning disable S3776
    private static void A4(IContainer container, Document c, Company company, byte[] logo)
#pragma warning restore S3776
    {
        container.Column(column =>
        {
            column.Spacing(14);
            column.Item().Row(row =>
            {
                // A la izquierda, logo y datos del emisor; a la derecha, el recuadro del RUC con la misma altura y su
                // contenido centrado, sea cual sea la forma del logo.
                row.RelativeItem().PaddingRight(14).AlignMiddle().Element(e => A4Issuer(e, company, logo));
                row.ConstantItem(190).Border(1).BorderColor(Line).Background(Background).Padding(10).AlignMiddle().Column(box =>
                {
                    box.Spacing(3);
                    box.Item().AlignCenter().Text($"{AppResponseMessages.DocumentLabels.RucShort} {company.Ruc}").Bold().FontSize(11);
                    box.Item().AlignCenter().Text(Name(c.DocumentType).ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(11);
                    box.Item().AlignCenter().Text(SeriesNumber(c)).Bold().FontSize(13);
                });
            });

            column.Item().Border(1).BorderColor(Line).Padding(10).Row(row =>
            {
                row.RelativeItem(3).Column(customer =>
                {
                    customer.Spacing(3);
                    Data(customer, AppResponseMessages.DocumentLabels.Client, c.CustomerName);
                    if (HasDocument(c))
                    {
                        Data(customer, CustomerDocumentType(c.CustomerDocumentType), c.CustomerDocumentNumber);
                    }

                    if (!string.IsNullOrWhiteSpace(c.CustomerAddress))
                    {
                        Data(customer, AppResponseMessages.DocumentLabels.Address, c.CustomerAddress);
                    }

                    if (ModifiedDocument(c) is { } modified)
                    {
                        Data(customer, AppResponseMessages.DocumentLabels.ModifiedDocument, modified);
                        Data(customer, AppResponseMessages.DocumentLabels.Reason, $"{c.ReasonCode} - {c.DescriptionReason}");
                    }
                });
                row.RelativeItem(2).PaddingLeft(10).Column(data =>
                {
                    data.Spacing(3);
                    Data(data, AppResponseMessages.DocumentLabels.IssueDate, c.IssueDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                    if (c.DueDate is { } expires)
                    {
                        Data(data, AppResponseMessages.DocumentLabels.DueDate, expires.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                    }

                    Data(data, AppResponseMessages.DocumentLabels.Currency, c.Currency == Currency.Soles ? AppResponseMessages.DocumentLabels.Soles : AppResponseMessages.DocumentLabels.Dollars);
                    if (c.DocumentType is DocumentType.Invoice or DocumentType.Receipt)
                    {
                        Data(data, AppResponseMessages.DocumentLabels.PaymentMethod, c.PaymentTerms == Common.Enums.PaymentTerms.Credit ? AppResponseMessages.DocumentLabels.Credit : AppResponseMessages.DocumentLabels.Cash);
                    }
                });
            });

            // La columna "Desc." solo aparece si algún ítem tiene descuento; el precio unitario es el de lista (antes del
            // descuento) y el total de la línea, lo que se cobra.
            var withDiscount = c.Items.Any(i => i.Discount > 0);
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(45);
                    columns.ConstantColumn(38);
                    columns.RelativeColumn();
                    columns.ConstantColumn(70);
                    if (withDiscount)
                    {
                        columns.ConstantColumn(60);
                    }

                    columns.ConstantColumn(75);
                });
                table.Header(header =>
                {
                    header.Cell().Element(Header).AlignRight().Text(AppResponseMessages.DocumentLabels.QuantityShort).Bold();
                    header.Cell().Element(Header).AlignCenter().Text(AppResponseMessages.DocumentLabels.UnitShort).Bold();
                    header.Cell().Element(Header).Text(AppResponseMessages.DocumentLabels.Description).Bold();
                    header.Cell().Element(Header).AlignRight().Text(AppResponseMessages.DocumentLabels.UnitPrice).Bold();
                    if (withDiscount)
                    {
                        header.Cell().Element(Header).AlignRight().Text(AppResponseMessages.DocumentLabels.DiscountShort).Bold();
                    }

                    header.Cell().Element(Header).AlignRight().Text(AppResponseMessages.DocumentLabels.Total).Bold();
                });
                foreach (var item in c.Items.OrderBy(x => x.Order))
                {
                    table.Cell().Element(Cell).AlignRight().Text(Quantity(item.Quantity));
                    table.Cell().Element(Cell).AlignCenter().Text(item.UnitOfMeasure);
                    table.Cell().Element(Cell).Text(item.Description);
                    table.Cell().Element(Cell).AlignRight().Text(Number(ItemAmounts.ListPrice(item)));
                    if (withDiscount)
                    {
                        var discount = ItemAmounts.DiscountWithIgv(item);
                        table.Cell().Element(Cell).AlignRight().Text(discount > 0 ? $"-{Number(discount)}" : string.Empty);
                    }

                    table.Cell().Element(Cell).AlignRight().Text(Number(item.Total));
                }
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().PaddingRight(16).Column(left =>
                {
                    left.Spacing(3);
                    left.Item().Text(t =>
                    {
                        t.Span(AppResponseMessages.DocumentLabels.AmountInWords + " ").Bold();
                        t.Span(c.AmountInWords);
                    });
                    Installments(left, c);
                    Legends(left, c, 8);
                });
                row.ConstantItem(210).Border(1).BorderColor(Line).Padding(10).Column(totals => Totals(totals, c, 10.5f));
            });

            column.Item().PaddingTop(16).AlignCenter().Column(footer => Footer(footer, c, company, 120));
        });
    }

    /// <summary>
    /// Logo y datos del emisor en el A4. Un logo horizontal (más de 1,8 veces más ancho que alto) va encima de los datos,
    /// con más ancho; uno cuadrado o vertical va al costado, para no estirar la cabecera.
    /// </summary>
    /// <param name="container">Espacio de la izquierda de la cabecera.</param>
    /// <param name="company">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
    private static void A4Issuer(IContainer container, Company company, byte[] logo)
    {
        if (logo is not null && ImageProportion.Read(logo) > 1.8)
        {
            container.Column(column =>
            {
                column.Spacing(8);
                column.Item().AlignLeft().MaxWidth(220).MaxHeight(50).Image(logo).FitArea();
                column.Item().Element(e => A4IssuerData(e, company));
            });
            return;
        }

        container.Row(row =>
        {
            if (logo is not null)
            {
                row.AutoItem().PaddingRight(14).AlignMiddle().MaxWidth(110).MaxHeight(70).Image(logo).FitArea();
            }

            row.RelativeItem().AlignMiddle().Element(e => A4IssuerData(e, company));
        });
    }

    /// <summary>Razón social, nombre comercial, dirección y contactos del emisor en el A4.</summary>
    /// <param name="container">Espacio de los datos.</param>
    /// <param name="company">Emisor.</param>
    private static void A4IssuerData(IContainer container, Company company)
    {
        container.Column(issuer =>
        {
            issuer.Spacing(1.5f);
            issuer.Item().PaddingBottom(2).Text(company.LegalName).Bold().FontSize(13);
            if (!string.IsNullOrWhiteSpace(company.TradeName) && company.TradeName != company.LegalName)
            {
                issuer.Item().Text(company.TradeName).FontColor(Soft);
            }

            issuer.Item().Text(IssuerAddress(company)).FontColor(Soft);
            foreach (var contact in Contacts(company))
            {
                issuer.Item().Text(contact).FontColor(Soft);
            }
        });
    }

    /// <summary>Formato ticket de 80 mm: centrado y en una sola columna.</summary>
    /// <param name="container">Contenido de la página.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="company">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
#pragma warning disable S3776
    private static void Ticket(IContainer container, Document c, Company company, byte[] logo)
#pragma warning restore S3776
    {
        // Entre grupos hay aire (Spacing del contenedor); dentro de cada grupo, las líneas van juntas pero legibles.
        container.Column(column =>
        {
            column.Spacing(7);
            if (logo is not null)
            {
                // En el ticket va centrado arriba, hasta 56 × 18 mm (las tiqueteras imprimen en blanco y negro).
                // MaxWidth (no Width) deja que el recuadro tome el ancho real de la imagen, así AlignCenter la centra.
                column.Item().AlignCenter().MaxWidth(56, Unit.Millimetre).MaxHeight(18, Unit.Millimetre).Image(logo).FitArea();
            }

            column.Item().AlignCenter().Column(issuer =>
            {
                issuer.Spacing(1.5f);
                issuer.Item().AlignCenter().Text(company.LegalName).Bold().FontSize(10);
                if (!string.IsNullOrWhiteSpace(company.TradeName) && company.TradeName != company.LegalName)
                {
                    issuer.Item().AlignCenter().Text(company.TradeName);
                }

                issuer.Item().AlignCenter().Text($"{AppResponseMessages.DocumentLabels.RucShort} {company.Ruc}").Bold();
                issuer.Item().AlignCenter().Text(IssuerAddress(company)).FontSize(7).FontColor(Soft);
                foreach (var contact in Contacts(company))
                {
                    issuer.Item().AlignCenter().Text(contact).FontSize(7).FontColor(Soft);
                }
            });

            column.Item().BorderTop(0.6f).BorderBottom(0.6f).BorderColor(Line).PaddingVertical(5).Column(container =>
            {
                container.Spacing(1);
                container.Item().AlignCenter().Text(Name(c.DocumentType).ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(9);
                container.Item().AlignCenter().Text(SeriesNumber(c)).Bold().FontSize(10);
            });

            column.Item().Column(data =>
            {
                data.Spacing(2);
                Data(data, AppResponseMessages.DocumentLabels.IssueDate, c.IssueDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                Data(data, AppResponseMessages.DocumentLabels.Client, c.CustomerName);
                if (HasDocument(c))
                {
                    Data(data, CustomerDocumentType(c.CustomerDocumentType), c.CustomerDocumentNumber);
                }

                if (!string.IsNullOrWhiteSpace(c.CustomerAddress))
                {
                    Data(data, AppResponseMessages.DocumentLabels.Address, c.CustomerAddress);
                }

                if (ModifiedDocument(c) is { } modified)
                {
                    Data(data, AppResponseMessages.DocumentLabels.ModifiedDocument, modified);
                    Data(data, AppResponseMessages.DocumentLabels.Reason, $"{c.ReasonCode} - {c.DescriptionReason}");
                }

                if (c.DocumentType is DocumentType.Invoice or DocumentType.Receipt)
                {
                    Data(data, AppResponseMessages.DocumentLabels.PaymentMethod, c.PaymentTerms == Common.Enums.PaymentTerms.Credit ? AppResponseMessages.DocumentLabels.Credit : AppResponseMessages.DocumentLabels.Cash);
                }
            });

            // Ticket compacto: una línea por ítem (cantidad, descripción e importe antes del descuento). Debajo, solo si
            // hace falta, "2 x 10.00" y la línea del descuento; la descripción larga pasa a la siguiente fila.
            var items = c.Items.OrderBy(x => x.Order).ToList();
            column.Item().Column(detail =>
            {
                detail.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(26);
                        columns.RelativeColumn();
                        columns.ConstantColumn(44);
                    });
                    table.Header(header =>
                    {
                        header.Cell().Element(TicketHeader).AlignRight().Text(AppResponseMessages.DocumentLabels.QuantityShort).Bold();
                        header.Cell().Element(TicketHeader).PaddingLeft(4).Text(AppResponseMessages.DocumentLabels.Description).Bold();
                        header.Cell().Element(TicketHeader).AlignRight().Text(AppResponseMessages.DocumentLabels.Total).Bold();
                    });
                    foreach (var item in items)
                    {
                        ItemTicket(table, item);
                    }
                });
                detail.Item().PaddingTop(3).Text($"{AppResponseMessages.DocumentLabels.ItemCount} {items.Count}").FontSize(7).FontColor(Soft);
            });

            column.Item().Column(totals => Totals(totals, c, 9));

            column.Item().BorderTop(0.6f).BorderColor(Line).PaddingTop(5).Column(closing =>
            {
                closing.Spacing(2);
                closing.Item().Text(t =>
                {
                    t.Span(AppResponseMessages.DocumentLabels.AmountInWords + " ").Bold();
                    t.Span(c.AmountInWords);
                });
                Installments(closing, c);
                Legends(closing, c, 7);
            });

            column.Item().PaddingTop(3).AlignCenter().Column(footer => Footer(footer, c, company, 105));
        });
    }

    /// <summary>
    /// Un ítem del ticket compacto: cantidad, descripción e importe antes del descuento en una línea; debajo, si la
    /// cantidad no es 1, "2 x 10.00", y si tiene descuento, su línea con el importe en negativo.
    /// </summary>
    /// <param name="table">Tabla de ítems del ticket.</param>
    /// <param name="item">Ítem.</param>
    private static void ItemTicket(TableDescriptor table, DocumentLine item)
    {
        var discount = ItemAmounts.DiscountWithIgv(item);
        var detail = item.Quantity != 1 || discount > 0;
        table.Cell().Element(detail ? TicketCellWithoutEdge : TicketCell).AlignRight().Text(Quantity(item.Quantity));
        table.Cell().Element(detail ? TicketCellWithoutEdge : TicketCell).PaddingLeft(4).Text(item.Description);
        table.Cell().Element(detail ? TicketCellWithoutEdge : TicketCell).AlignRight().Text(Number(item.Total + discount));
        if (!detail)
        {
            return;
        }

        table.Cell().Element(TicketCellDetail);
        table.Cell().Element(TicketCellDetail).PaddingLeft(4).Column(lines =>
        {
            if (item.Quantity != 1)
            {
                lines.Item().Text($"{Quantity(item.Quantity)} x {Number(ItemAmounts.ListPrice(item))}").FontSize(7).FontColor(Soft);
            }

            if (discount > 0)
            {
                lines.Item().Text(AppResponseMessages.DocumentLabels.ItemDiscount).FontSize(7).FontColor(Soft);
            }
        });
        table.Cell().Element(TicketCellDetail).AlignBottom().AlignRight().Text(discount > 0 ? $"-{Number(discount)}" : string.Empty).FontSize(7).FontColor(Soft);
    }

    /// <summary>Totales por tipo de operación, impuestos y total a pagar (solo las líneas con importe).</summary>
    /// <param name="column">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="totalSize">Tamaño de letra del total.</param>
    private static void Totals(ColumnDescriptor column, Document c, float totalSize)
    {
        column.Spacing(2.5f);
        var symbol = Symbol(c.Currency);
        void Line(string label, decimal amount, bool always = false)
        {
            if (always || amount != 0)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(label);
                    row.AutoItem().Text($"{symbol} {Number(amount)}");
                });
            }
        }

        // Descuentos de los ítems con IGV (lo que el cliente dejó de pagar), antes de las bases imponibles.
        var itemDiscounts = c.Items.Sum(ItemAmounts.DiscountWithIgv);
        if (itemDiscounts > 0)
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(AppResponseMessages.DocumentLabels.TotalDiscounts);
                row.AutoItem().Text($"-{symbol} {Number(itemDiscounts)}");
            });
        }

        Line(AppResponseMessages.DocumentLabels.TaxedOperations, c.TaxableTotal);
        Line(AppResponseMessages.DocumentLabels.ExemptOperations, c.ExemptTotal);
        Line(AppResponseMessages.DocumentLabels.UnaffectedOperations, c.NontaxableTotal);
        Line(AppResponseMessages.DocumentLabels.ExportOperations, c.ExportTotal);
        Line(AppResponseMessages.DocumentLabels.FreeOperations, c.FreeTotal);
        Line(AppResponseMessages.DocumentLabels.GlobalDiscount, c.GlobalDiscount);
        Line(string.Format(CultureInfo.InvariantCulture, AppResponseMessages.DocumentLabels.Igv, c.IgvPercentage), c.TotalIgv, always: true);
        Line(AppResponseMessages.DocumentLabels.Icbper, c.TotalIcbper);
        if (c.PrepaymentsTotal > 0)
        {
            Line(AppResponseMessages.DocumentLabels.SalePrice, c.SalePriceTotal);
            Line(AppResponseMessages.DocumentLabels.Advances, -c.PrepaymentsTotal);
        }

        column.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Black).PaddingTop(5).Row(row =>
        {
            row.RelativeItem().Text(AppResponseMessages.DocumentLabels.Total.ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(totalSize);
            row.AutoItem().Text($"{symbol} {Number(c.Total)}").Bold().FontSize(totalSize);
        });
    }

    /// <summary>Cuotas de una venta al crédito.</summary>
    /// <param name="column">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    private static void Installments(ColumnDescriptor column, Document c)
    {
        if (c.PaymentTerms != Common.Enums.PaymentTerms.Credit || c.Installments.Count == 0)
        {
            return;
        }

        column.Item().Text(AppResponseMessages.DocumentLabels.Installments).Bold();
        foreach (var installment in c.Installments.OrderBy(x => x.Number))
        {
            column.Item().Text(string.Format(CultureInfo.InvariantCulture, AppResponseMessages.DocumentLabels.Installment, installment.Number, Symbol(c.Currency), Number(installment.Amount), installment.DueDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Leyendas de las operaciones (anticipo, exportación, detracción, percepción, retención) y observaciones.</summary>
    /// <param name="column">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="size">Tamaño de letra.</param>
    private static void Legends(ColumnDescriptor column, Document c, float size)
    {
        foreach (var line in Operations(c))
        {
            column.Item().Text(line).FontSize(size);
        }

        if (!string.IsNullOrWhiteSpace(c.Observations))
        {
            column.Item().Text(t =>
            {
                t.Span(AppResponseMessages.DocumentLabels.Observations + ": ").Bold().FontSize(size);
                t.Span(c.Observations).FontSize(size);
            });
        }
    }

    /// <summary>QR, hash y leyenda de representación impresa, centrados.</summary>
    /// <param name="column">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="company">Emisor.</param>
    /// <param name="qrWidth">Ancho del QR en puntos.</param>
    private static void Footer(ColumnDescriptor column, Document c, Company company, float qrWidth)
    {
        column.Spacing(2);
        column.Item().PaddingBottom(4).AlignCenter().Width(qrWidth).Image(Qr(c, company));
        column.Item().AlignCenter().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Hash, c.HashCode ?? AppResponseMessages.DocumentLabels.Pending)).FontSize(7).FontColor(Soft);
        column.Item().AlignCenter().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.PrintedDocument, Name(c.DocumentType))).FontSize(7.5f).Bold();
        column.Item().AlignCenter().Text(AppResponseMessages.DocumentNotices.ConsultAtSunat).FontSize(7).FontColor(Soft);
    }

    /// <summary>Una línea "Etiqueta: valor" con la etiqueta en negrita.</summary>
    /// <param name="column">Dónde se escribe.</param>
    /// <param name="label">Etiqueta.</param>
    /// <param name="value">Valor.</param>
    private static void Data(ColumnDescriptor column, string label, string value)
    {
        column.Item().Text(t =>
        {
            t.Span(label + ": ").Bold();
            t.Span(value ?? string.Empty);
        });
    }

    /// <summary>Celda de la cabecera de la tabla A4.</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer Header(IContainer cell)
    {
        return cell.Background(Background).BorderBottom(1).BorderColor(Line).PaddingVertical(5).PaddingHorizontal(4);
    }

    /// <summary>Celda de un ítem en la tabla A4.</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer Cell(IContainer cell)
    {
        return cell.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(4);
    }

    /// <summary>Celda de la cabecera de la tabla del ticket.</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer TicketHeader(IContainer cell)
    {
        return cell.BorderTop(0.6f).BorderBottom(0.6f).BorderColor(Line).PaddingVertical(3);
    }

    /// <summary>Celda de la primera línea de un ítem del ticket que lleva detalle debajo (sin borde inferior).</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer TicketCellWithoutEdge(IContainer cell)
    {
        return cell.PaddingTop(3);
    }

    /// <summary>Celda del detalle de un ítem del ticket ("2 x 10.00", descuento), que cierra con el borde.</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer TicketCellDetail(IContainer cell)
    {
        return cell.BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).PaddingBottom(3);
    }

    /// <summary>Celda de un ítem en el ticket.</summary>
    /// <param name="cell">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer TicketCell(IContainer cell)
    {
        return cell.BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);
    }

    /// <summary>Dirección del emisor: "AV. LOS PINOS 123, URB. X, LIMA - LIMA - LIMA" (distrito, provincia, departamento).</summary>
    /// <param name="company">Emisor.</param>
    /// <returns>La dirección.</returns>
    private static string IssuerAddress(Company company)
    {
        var location = string.Join(" - ", new[] { company.District, company.Province, company.Department }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return string.Join(", ", new[] { company.Address, company.Neighborhood, location }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    /// <summary>
    /// Teléfono, correo y web del emisor, solo los registrados y sin etiqueta, como el resto de sus datos
    /// (la cuenta de detracciones no va aquí).
    /// </summary>
    /// <param name="company">Emisor.</param>
    /// <returns>Los datos de contacto.</returns>
    private static List<string> Contacts(Company company)
    {
        return [.. new[] { company.Phone, company.Email, company.WebSite }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())];
    }

    /// <summary>Serie y número con 8 dígitos.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>"F001-00000003".</returns>
    private static string SeriesNumber(Document c)
    {
        return $"{c.Series}-{c.Number.ToString("00000000", CultureInfo.InvariantCulture)}";
    }

    /// <summary>En una nota: el comprobante que modifica.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>"F001-00000001" o <c>null</c>.</returns>
    private static string ModifiedDocument(Document c)
    {
        return !string.IsNullOrWhiteSpace(c.ModifiedDocumentSeries) && c.ModifiedDocumentNumber is { } number
            ? $"{c.ModifiedDocumentSeries}-{number.ToString("00000000", CultureInfo.InvariantCulture)}"
            : null;
    }

    /// <summary>Si el cliente tiene un documento que mostrar (no "clientes varios").</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns><c>true</c> si se muestra.</returns>
    private static bool HasDocument(Document c)
    {
        return c.CustomerDocumentType != IdentityDocumentType.WithoutDocument
            && !string.IsNullOrWhiteSpace(c.CustomerDocumentNumber) && c.CustomerDocumentNumber != "-";
    }

    /// <summary>Nombre corto del documento del cliente (RUC, DNI…), en lugar del código del catálogo 06.</summary>
    /// <param name="type">Código del catálogo 06.</param>
    /// <returns>El nombre corto.</returns>
    private static string CustomerDocumentType(string type)
    {
        return type switch
        {
            IdentityDocumentType.Ruc => AppResponseMessages.DocumentLabels.RucShort,
            IdentityDocumentType.Dni => AppResponseMessages.DocumentLabels.DniShort,
            IdentityDocumentType.ForeignerCard => AppResponseMessages.DocumentLabels.ForeignCardShort,
            IdentityDocumentType.Passport => AppResponseMessages.DocumentLabels.PassportShort,
            _ => AppResponseMessages.DocumentLabels.IdentityDocument
        };
    }

    /// <summary>Símbolo de la moneda.</summary>
    /// <param name="currency">Código ISO.</param>
    /// <returns>"S/" o "US$".</returns>
    private static string Symbol(string currency)
    {
        return currency == Currency.Soles ? "S/" : "US$";
    }

    /// <summary>Importe con separador de miles y dos decimales ("1,234.50").</summary>
    /// <param name="amount">Importe.</param>
    /// <returns>El texto.</returns>
    private static string Number(decimal amount)
    {
        return amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>Nombre del tipo de comprobante ("Factura electrónica").</summary>
    /// <param name="type">Catálogo 01.</param>
    /// <returns>El nombre.</returns>
    private static string Name(string type)
    {
        return type switch
        {
            DocumentType.Invoice => AppResponseMessages.DocumentLabels.Invoice,
            DocumentType.Receipt => AppResponseMessages.DocumentLabels.Receipt,
            DocumentType.CreditNote => AppResponseMessages.DocumentLabels.CreditNote,
            DocumentType.DebitNote => AppResponseMessages.DocumentLabels.DebitNote,
            _ => AppResponseMessages.DocumentLabels.ElectronicDocument
        };
    }

    /// <summary>Cantidad sin ceros de más ("2", "1.5").</summary>
    /// <param name="quantity">Cantidad.</param>
    /// <returns>El texto.</returns>
    private static string Quantity(decimal quantity)
    {
        return quantity.ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Leyendas de las operaciones tributarias del comprobante: anticipo, anticipos deducidos, exportación,
    /// detracción, percepción y retención.
    /// </summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>Líneas a imprimir.</returns>
    private static IEnumerable<string> Operations(Document c)
    {
        if (c.IsPrepayment)
        {
            yield return AppResponseMessages.DocumentNotices.AdvanceReceipt;
        }

        foreach (var prepayment in c.Prepayments.OrderBy(a => a.Order))
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.AdvanceDeducted, prepayment.SeriesNumber, prepayment.PaymentDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), c.Currency, prepayment.Total);
        }

        if (c.ExportTotal > 0)
        {
            yield return AppResponseMessages.DocumentNotices.ExportExempt;
        }

        if (c.ExchangeRate is > 0 && c.Currency != Currency.Soles)
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.ExchangeRate, c.ExchangeRate.Value.ToString("0.000", CultureInfo.InvariantCulture));
        }

        if (c.DetractionCode is not null)
        {
            yield return AppResponseMessages.DocumentNotices.DetractionNotice;
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.DetractionDetails, c.DetractionCode, c.DetractionPercentage, c.DetractionAmount, c.AccountDetraction);
        }

        if (c.PerceptionCode is not null)
        {
            yield return AppResponseMessages.DocumentNotices.PerceptionNotice;
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.PerceptionDetails, c.PerceptionPercentage, c.PerceptionAmount, c.TotalPerception);
        }

        if (c.WithholdingAmount is > 0)
        {
            yield return string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.RetentionDetails, c.WithholdingPercentage, c.Currency, c.WithholdingAmount, c.WithholdingBase);
        }
    }

    /// <summary>
    /// Formato QR de SUNAT: RUC|tipo|serie|número|IGV|total|fecha|tipoDocCliente|docCliente|hash|.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static byte[] Qr(Document document, Company company)
    {
        var content = string.Join('|', company.Ruc, document.DocumentType, document.Series,
            document.Number.ToString(CultureInfo.InvariantCulture), document.TotalIgv.ToString("0.00", CultureInfo.InvariantCulture),
            document.Total.ToString("0.00", CultureInfo.InvariantCulture), document.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            document.CustomerDocumentType, document.CustomerDocumentNumber, document.HashCode ?? string.Empty) + "|";
        using var data = QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.Q);

        return new PngByteQRCode(data).GetGraphic(8);
    }
}