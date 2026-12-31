using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Documents.DespatchAdvices;

/// <summary>
/// Representación impresa de la Guía de Remisión Electrónica (A4 o ticket de 80 mm). El QR lleva el enlace de consulta
/// que SUNAT devuelve en el CDR; mientras no exista, lleva los datos de la guía.
/// </summary>
public sealed class DespatchAdvicePdfGenerator : IDespatchAdvicePdfGenerator
{
    private static readonly Dictionary<string, string> Documents = new()
    {
        ["0"] = "Doc. no domiciliado",
        ["1"] = "DNI",
        ["4"] = "C.E.",
        ["6"] = "RUC",
        ["7"] = "Pasaporte"
    };

    /// <summary>Genera el PDF con QR de la GRE.</summary>
    /// <param name="despatchAdvice">Guía que se imprime.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="format">A4 o ticket.</param>
    /// <param name="transferReasonName">Descripción del motivo de traslado (catálogo 20 de la tabla); si es nula, se imprime el código.</param>
    /// <returns>El contenido del PDF.</returns>
#pragma warning disable S3776
    public byte[] Generate(DespatchAdvice despatchAdvice, Company company, DocumentPdfFormat format, string transferReasonName)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(despatchAdvice);
        ArgumentNullException.ThrowIfNull(company);
        var ticket = format == DocumentPdfFormat.Ticket;

        return QuestPDF.Fluent.Document.Create(container => container.Page(page =>
        {
            if (ticket)
            {
                page.ContinuousSize(80, Unit.Millimetre);
                page.Margin(3, Unit.Millimetre);
            }
            else
            {
                page.Size(PageSizes.A4);
                page.Margin(12, Unit.Millimetre);
            }

            page.DefaultTextStyle(x => x.FontSize(ticket ? 7.5f : 9));
            page.Content().Column(column =>
            {
                column.Spacing(ticket ? 3 : 5);
                Header(column, despatchAdvice, company, ticket);
                column.Item().LineHorizontal(0.5f);

                Section(column, AppResponseMessages.DocumentLabels.TransferDetails, content =>
                {
                    Data(content, AppResponseMessages.DocumentLabels.IssueDate, despatchAdvice.IssueDate == default ? despatchAdvice.CreatedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : despatchAdvice.IssueDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                    var publicValue = despatchAdvice.Type == DespatchAdviceType.Sender && despatchAdvice.TransportMode == "01";
                    Data(content, publicValue ? AppResponseMessages.DocumentLabels.CarrierDelivery : AppResponseMessages.DocumentLabels.TransferStart, despatchAdvice.TransferStartDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                    if (despatchAdvice.Type == DespatchAdviceType.Sender)
                    {
                        var reason = transferReasonName ?? despatchAdvice.TransferReason;
                        Data(content, AppResponseMessages.DocumentLabels.Reason, string.IsNullOrWhiteSpace(despatchAdvice.ReasonDescription) ? reason : $"{reason}: {despatchAdvice.ReasonDescription}");
                        Data(content, AppResponseMessages.DocumentLabels.TransportMode, (publicValue ? AppResponseMessages.DocumentLabels.PublicTransport : AppResponseMessages.DocumentLabels.PrivateTransport) + (despatchAdvice.LM1Vehicle ? AppResponseMessages.DocumentLabels.SmallVehicleSuffix : string.Empty));
                    }
                    else
                    {
                        Data(content, AppResponseMessages.DocumentLabels.FreightPayer, despatchAdvice.FreightPayer == "ThirdParty" ? $"{despatchAdvice.PayerName} ({IdentityDocument(despatchAdvice.PayerDocumentType, despatchAdvice.PayerDocumentNumber)})" : AppResponseMessages.DocumentLabels.Sender);
                    }

                    Data(content, AppResponseMessages.DocumentLabels.GrossWeight, $"{despatchAdvice.GrossWeight.ToString("0.###", CultureInfo.InvariantCulture)} {(despatchAdvice.WeightUnit == "TNE" ? "t" : "kg")}");
                });

                Section(column, AppResponseMessages.DocumentLabels.Parties, content =>
                {
                    if (despatchAdvice.Type == DespatchAdviceType.Carrier)
                    {
                        Data(content, AppResponseMessages.DocumentLabels.Sender, $"{despatchAdvice.SenderName} ({IdentityDocument(despatchAdvice.SenderDocumentType, despatchAdvice.SenderDocumentNumber)})");
                    }

                    Data(content, AppResponseMessages.DocumentLabels.Recipient, $"{despatchAdvice.RecipientName} ({IdentityDocument(despatchAdvice.RecipientDocumentType, despatchAdvice.RecipientDocumentNumber)})");
                    if (!string.IsNullOrWhiteSpace(despatchAdvice.ProviderDocumentNumber))
                    {
                        Data(content, AppResponseMessages.DocumentLabels.Supplier, $"{despatchAdvice.ProviderName} ({IdentityDocument(despatchAdvice.ProviderDocumentType, despatchAdvice.ProviderDocumentNumber)})");
                    }

                    if (!string.IsNullOrWhiteSpace(despatchAdvice.BuyerDocumentNumber))
                    {
                        Data(content, AppResponseMessages.DocumentLabels.Buyer, $"{despatchAdvice.BuyerName} ({IdentityDocument(despatchAdvice.BuyerDocumentType, despatchAdvice.BuyerDocumentNumber)})");
                    }
                });

                Section(column, AppResponseMessages.DocumentLabels.Route, content =>
                {
                    Data(content, AppResponseMessages.DocumentLabels.Origin, Point(despatchAdvice.DepartureAddress, despatchAdvice.DepartureUbigeo, despatchAdvice.DepartureEstablishmentCode));
                    Data(content, AppResponseMessages.DocumentLabels.Destination, Point(despatchAdvice.ArrivalAddress, despatchAdvice.ArrivalUbigeo, despatchAdvice.ArrivalEstablishmentCode));
                });

                if (!string.IsNullOrWhiteSpace(despatchAdvice.CarrierRuc) || !string.IsNullOrWhiteSpace(despatchAdvice.VehiclePlate) || !string.IsNullOrWhiteSpace(despatchAdvice.CarrierMtcRecord))
                {
                    Section(column, AppResponseMessages.DocumentLabels.Transport, content =>
                    {
                        if (!string.IsNullOrWhiteSpace(despatchAdvice.CarrierRuc))
                        {
                            Data(content, AppResponseMessages.DocumentLabels.Carrier, $"{despatchAdvice.CarrierLegalName} (RUC {despatchAdvice.CarrierRuc})");
                        }

                        if (!string.IsNullOrWhiteSpace(despatchAdvice.CarrierMtcRecord))
                        {
                            Data(content, AppResponseMessages.DocumentLabels.MtcRegistration, despatchAdvice.CarrierMtcRecord);
                        }

                        if (!string.IsNullOrWhiteSpace(despatchAdvice.VehiclePlate))
                        {
                            Data(content, AppResponseMessages.DocumentLabels.Vehicle, despatchAdvice.VehiclePlate);
                            Data(content, AppResponseMessages.DocumentLabels.Driver, $"{despatchAdvice.DriverNames} {despatchAdvice.DriverSurnames} ({IdentityDocument(despatchAdvice.DriverDocumentType, despatchAdvice.DriverDocumentNumber)}) · Licencia {despatchAdvice.DriverLicense}");
                        }
                    });
                }

                if (despatchAdvice.Documents.Count > 0)
                {
                    Section(column, AppResponseMessages.DocumentLabels.RelatedDocuments, content =>
                    {
                        foreach (var related in despatchAdvice.Documents.OrderBy(d => d.Order))
                        {
                            content.Item().Text(string.IsNullOrWhiteSpace(related.IssuerRuc)
                                ? $"{related.DocumentType} · {related.Number}"
                                : $"{related.DocumentType} · {related.Number} (RUC {related.IssuerRuc})");
                        }
                    });
                }

                column.Item().PaddingTop(2).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        if (!ticket)
                        {
                            columns.ConstantColumn(28);
                            columns.RelativeColumn(2);
                        }

                        columns.RelativeColumn(6);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1.5f);
                    });
                    table.Header(header =>
                    {
                        if (!ticket)
                        {
                            header.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.ItemNumber).Bold();
                            header.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.Code).Bold();
                        }

                        header.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.Goods).Bold();
                        header.Cell().BorderBottom(0.5f).AlignRight().Text(AppResponseMessages.DocumentLabels.Quantity).Bold();
                        header.Cell().BorderBottom(0.5f).AlignRight().Text(AppResponseMessages.DocumentLabels.UnitShort).Bold();
                    });
                    foreach (var item in despatchAdvice.Items.OrderBy(x => x.Order))
                    {
                        if (!ticket)
                        {
                            table.Cell().Text(item.Order.ToString(CultureInfo.InvariantCulture));
                            table.Cell().Text(item.Code ?? string.Empty);
                        }

                        table.Cell().Text(item.Description);
                        table.Cell().AlignRight().Text(item.Quantity.ToString("0.###", CultureInfo.InvariantCulture));
                        table.Cell().AlignRight().Text(item.UnitOfMeasure);
                    }
                });

                if (!string.IsNullOrWhiteSpace(despatchAdvice.Observations))
                {
                    column.Item().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Observations, despatchAdvice.Observations));
                }

                column.Item().AlignCenter().Width(ticket ? 110 : 120).Image(Qr(despatchAdvice, company));
                if (string.IsNullOrWhiteSpace(despatchAdvice.QrLink))
                {
                    column.Item().AlignCenter().Text(AppResponseMessages.DocumentNotices.GuideQrPending).FontSize(6.5f);
                }

                column.Item().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Hash, despatchAdvice.HashCode ?? AppResponseMessages.DocumentLabels.Pending)).FontSize(6.5f);
                column.Item().AlignCenter().Text(AppResponseMessages.DocumentLabels.GuideRepresentation).FontSize(6.5f);
            });
        })).GeneratePdf();
    }

    private static void Header(ColumnDescriptor column, DespatchAdvice despatchAdvice, Company company, bool ticket)
    {
        var title = despatchAdvice.Type == DespatchAdviceType.Sender
            ? AppResponseMessages.DocumentLabels.SenderGuide
            : AppResponseMessages.DocumentLabels.CarrierGuide;
        var number = $"{despatchAdvice.Series}-{despatchAdvice.Number:00000000}";
        if (ticket)
        {
            column.Item().AlignCenter().Text(company.LegalName).Bold();
            column.Item().AlignCenter().Text($"RUC {company.Ruc}");
            column.Item().AlignCenter().Text(company.Address).FontSize(6.5f);
            column.Item().AlignCenter().Text(title).Bold();
            column.Item().AlignCenter().Text(number).Bold();
            return;
        }

        column.Item().Row(row =>
        {
            row.RelativeItem(3).Column(data =>
            {
                data.Item().Text(company.LegalName).FontSize(12).Bold();
                if (!string.IsNullOrWhiteSpace(company.TradeName))
                {
                    data.Item().Text(company.TradeName);
                }

                data.Item().Text(company.Address);
                data.Item().Text($"{company.District} - {company.Province} - {company.Department}");
            });
            row.RelativeItem(2).Border(0.8f).Padding(6).Column(box =>
            {
                box.Item().AlignCenter().Text($"RUC {company.Ruc}").Bold();
                box.Item().AlignCenter().Text(title).Bold().FontSize(10);
                box.Item().AlignCenter().Text(number).Bold().FontSize(11);
            });
        });
    }

    private static void Section(ColumnDescriptor column, string title, Action<ColumnDescriptor> content)
    {
        column.Item().Column(section =>
        {
            section.Spacing(1);
            section.Item().Text(title).Bold();
            content(section);
        });
    }

    private static void Data(ColumnDescriptor column, string label, string value)
    {
        column.Item().Text(text =>
        {
            text.Span($"{label}: ").SemiBold();
            text.Span(value ?? string.Empty);
        });
    }

    private static string IdentityDocument(string type, string number)
    {
        var name = type is not null && Documents.TryGetValue(type, out var text) ? text : "Doc.";
        return $"{name} {number}";
    }

    private static string Point(string address, string ubigeo, string establishment)
    {
        var text = $"{address} (ubigeo {ubigeo})";
        return string.IsNullOrWhiteSpace(establishment) ? text : $"{text} · establecimiento {establishment}";
    }

    private static byte[] Qr(DespatchAdvice despatchAdvice, Company company)
    {
        var content = !string.IsNullOrWhiteSpace(despatchAdvice.QrLink)
            ? despatchAdvice.QrLink
            : string.Join('|', company.Ruc, ((byte)despatchAdvice.Type).ToString("00", CultureInfo.InvariantCulture), despatchAdvice.Series, despatchAdvice.Number.ToString(CultureInfo.InvariantCulture), despatchAdvice.TransferStartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), despatchAdvice.HashCode ?? string.Empty) + "|";
        using var data = QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(8);
    }
}