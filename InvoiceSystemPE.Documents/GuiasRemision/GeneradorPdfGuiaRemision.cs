using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace InvoiceSystemPE.Documents.GuiasRemision;

/// <summary>
/// Representación impresa de la Guía de Remisión Electrónica (A4 o ticket de 80 mm). El QR lleva el enlace de consulta
/// que SUNAT devuelve en el CDR; mientras no exista, lleva los datos de la guía.
/// </summary>
public sealed class GeneradorPdfGuiaRemision : IGeneradorPdfGuiaRemision
{
    private static readonly Dictionary<string, string> Motivos = new()
    {
        ["01"] = "Venta",
        ["02"] = "Compra",
        ["03"] = "Venta con entrega a terceros",
        ["04"] = "Traslado entre establecimientos de la misma empresa",
        ["05"] = "Consignación",
        ["06"] = "Devolución",
        ["07"] = "Recojo de bienes transformados",
        ["13"] = "Otros",
        ["14"] = "Venta sujeta a confirmación del comprador",
        ["17"] = "Traslado de bienes para transformación",
        ["18"] = "Traslado emisor itinerante CP"
    };

    private static readonly Dictionary<string, string> Documentos = new()
    {
        ["0"] = "Doc. no domiciliado",
        ["1"] = "DNI",
        ["4"] = "C.E.",
        ["6"] = "RUC",
        ["7"] = "Pasaporte"
    };

    /// <inheritdoc />
#pragma warning disable S3776
    public byte[] Generar(GuiaRemision guia, Empresa empresa, FormatoPdfComprobante formato)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(guia);
        ArgumentNullException.ThrowIfNull(empresa);
        var ticket = formato == FormatoPdfComprobante.Ticket;

        return Document.Create(documento => documento.Page(pagina =>
        {
            if (ticket)
            {
                pagina.ContinuousSize(80, Unit.Millimetre);
                pagina.Margin(3, Unit.Millimetre);
            }
            else
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(12, Unit.Millimetre);
            }

            pagina.DefaultTextStyle(x => x.FontSize(ticket ? 7.5f : 9));
            pagina.Content().Column(columna =>
            {
                columna.Spacing(ticket ? 3 : 5);
                Cabecera(columna, guia, empresa, ticket);
                columna.Item().LineHorizontal(0.5f);

                Seccion(columna, AppResponseMessages.DocumentLabels.TransferDetails, contenido =>
                {
                    Dato(contenido, AppResponseMessages.DocumentLabels.IssueDate, guia.FechaEmision == default ? guia.CreadoEl.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : guia.FechaEmision.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                    var publico = guia.Tipo == TipoGuiaRemision.Remitente && guia.ModalidadTransporte == "01";
                    Dato(contenido, publico ? AppResponseMessages.DocumentLabels.CarrierDelivery : AppResponseMessages.DocumentLabels.TransferStart, guia.FechaInicioTraslado.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                    if (guia.Tipo == TipoGuiaRemision.Remitente)
                    {
                        var motivo = Motivos.TryGetValue(guia.MotivoTraslado, out var nombre) ? nombre : guia.MotivoTraslado;
                        Dato(contenido, AppResponseMessages.DocumentLabels.Reason, string.IsNullOrWhiteSpace(guia.DescripcionMotivo) ? motivo : $"{motivo}: {guia.DescripcionMotivo}");
                        Dato(contenido, AppResponseMessages.DocumentLabels.TransportMode, (publico ? AppResponseMessages.DocumentLabels.PublicTransport : AppResponseMessages.DocumentLabels.PrivateTransport) + (guia.VehiculoM1L ? AppResponseMessages.DocumentLabels.SmallVehicleSuffix : string.Empty));
                    }
                    else
                    {
                        Dato(contenido, AppResponseMessages.DocumentLabels.FreightPayer, guia.PagadorFlete == "Tercero" ? $"{guia.PagadorNombre} ({Documento(guia.PagadorTipoDocumento, guia.PagadorNumeroDocumento)})" : AppResponseMessages.DocumentLabels.Sender);
                    }

                    Dato(contenido, AppResponseMessages.DocumentLabels.GrossWeight, $"{guia.PesoBruto.ToString("0.###", CultureInfo.InvariantCulture)} {(guia.UnidadPeso == "TNE" ? "t" : "kg")}");
                });

                Seccion(columna, AppResponseMessages.DocumentLabels.Parties, contenido =>
                {
                    if (guia.Tipo == TipoGuiaRemision.Transportista)
                    {
                        Dato(contenido, AppResponseMessages.DocumentLabels.Sender, $"{guia.RemitenteNombre} ({Documento(guia.RemitenteTipoDocumento, guia.RemitenteNumeroDocumento)})");
                    }

                    Dato(contenido, AppResponseMessages.DocumentLabels.Recipient, $"{guia.DestinatarioNombre} ({Documento(guia.DestinatarioTipoDocumento, guia.DestinatarioNumeroDocumento)})");
                    if (!string.IsNullOrWhiteSpace(guia.ProveedorNumeroDocumento))
                    {
                        Dato(contenido, AppResponseMessages.DocumentLabels.Supplier, $"{guia.ProveedorNombre} ({Documento(guia.ProveedorTipoDocumento, guia.ProveedorNumeroDocumento)})");
                    }

                    if (!string.IsNullOrWhiteSpace(guia.CompradorNumeroDocumento))
                    {
                        Dato(contenido, AppResponseMessages.DocumentLabels.Buyer, $"{guia.CompradorNombre} ({Documento(guia.CompradorTipoDocumento, guia.CompradorNumeroDocumento)})");
                    }
                });

                Seccion(columna, AppResponseMessages.DocumentLabels.Route, contenido =>
                {
                    Dato(contenido, AppResponseMessages.DocumentLabels.Origin, Punto(guia.DireccionPartida, guia.UbigeoPartida, guia.CodigoEstablecimientoPartida));
                    Dato(contenido, AppResponseMessages.DocumentLabels.Destination, Punto(guia.DireccionLlegada, guia.UbigeoLlegada, guia.CodigoEstablecimientoLlegada));
                });

                if (!string.IsNullOrWhiteSpace(guia.TransportistaRuc) || !string.IsNullOrWhiteSpace(guia.VehiculoPlaca) || !string.IsNullOrWhiteSpace(guia.TransportistaRegistroMtc))
                {
                    Seccion(columna, AppResponseMessages.DocumentLabels.Transport, contenido =>
                    {
                        if (!string.IsNullOrWhiteSpace(guia.TransportistaRuc))
                        {
                            Dato(contenido, AppResponseMessages.DocumentLabels.Carrier, $"{guia.TransportistaRazonSocial} (RUC {guia.TransportistaRuc})");
                        }

                        if (!string.IsNullOrWhiteSpace(guia.TransportistaRegistroMtc))
                        {
                            Dato(contenido, AppResponseMessages.DocumentLabels.MtcRegistration, guia.TransportistaRegistroMtc);
                        }

                        if (!string.IsNullOrWhiteSpace(guia.VehiculoPlaca))
                        {
                            Dato(contenido, AppResponseMessages.DocumentLabels.Vehicle, guia.VehiculoPlaca);
                            Dato(contenido, AppResponseMessages.DocumentLabels.Driver, $"{guia.ConductorNombres} {guia.ConductorApellidos} ({Documento(guia.ConductorTipoDocumento, guia.ConductorNumeroDocumento)}) · Licencia {guia.ConductorLicencia}");
                        }
                    });
                }

                if (guia.Documentos.Count > 0)
                {
                    Seccion(columna, AppResponseMessages.DocumentLabels.RelatedDocuments, contenido =>
                    {
                        foreach (var relacionado in guia.Documentos.OrderBy(d => d.Orden))
                        {
                            contenido.Item().Text(string.IsNullOrWhiteSpace(relacionado.RucEmisor)
                                ? $"{relacionado.TipoDocumento} · {relacionado.Numero}"
                                : $"{relacionado.TipoDocumento} · {relacionado.Numero} (RUC {relacionado.RucEmisor})");
                        }
                    });
                }

                columna.Item().PaddingTop(2).Table(tabla =>
                {
                    tabla.ColumnsDefinition(columnas =>
                    {
                        if (!ticket)
                        {
                            columnas.ConstantColumn(28);
                            columnas.RelativeColumn(2);
                        }

                        columnas.RelativeColumn(6);
                        columnas.RelativeColumn(2);
                        columnas.RelativeColumn(1.5f);
                    });
                    tabla.Header(cabecera =>
                    {
                        if (!ticket)
                        {
                            cabecera.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.ItemNumber).Bold();
                            cabecera.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.Code).Bold();
                        }

                        cabecera.Cell().BorderBottom(0.5f).Text(AppResponseMessages.DocumentLabels.Goods).Bold();
                        cabecera.Cell().BorderBottom(0.5f).AlignRight().Text(AppResponseMessages.DocumentLabels.Quantity).Bold();
                        cabecera.Cell().BorderBottom(0.5f).AlignRight().Text(AppResponseMessages.DocumentLabels.UnitShort).Bold();
                    });
                    foreach (var item in guia.Items.OrderBy(x => x.Orden))
                    {
                        if (!ticket)
                        {
                            tabla.Cell().Text(item.Orden.ToString(CultureInfo.InvariantCulture));
                            tabla.Cell().Text(item.Codigo ?? string.Empty);
                        }

                        tabla.Cell().Text(item.Descripcion);
                        tabla.Cell().AlignRight().Text(item.Cantidad.ToString("0.###", CultureInfo.InvariantCulture));
                        tabla.Cell().AlignRight().Text(item.UnidadMedida);
                    }
                });

                if (!string.IsNullOrWhiteSpace(guia.Observaciones))
                {
                    columna.Item().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Observations, guia.Observaciones));
                }

                columna.Item().AlignCenter().Width(ticket ? 110 : 120).Image(Qr(guia, empresa));
                if (string.IsNullOrWhiteSpace(guia.EnlaceQr))
                {
                    columna.Item().AlignCenter().Text(AppResponseMessages.DocumentNotices.GuideQrPending).FontSize(6.5f);
                }

                columna.Item().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Hash, guia.CodigoHash ?? AppResponseMessages.DocumentLabels.Pending)).FontSize(6.5f);
                columna.Item().AlignCenter().Text(AppResponseMessages.DocumentLabels.GuideRepresentation).FontSize(6.5f);
            });
        })).GeneratePdf();
    }

    private static void Cabecera(ColumnDescriptor columna, GuiaRemision guia, Empresa empresa, bool ticket)
    {
        var titulo = guia.Tipo == TipoGuiaRemision.Remitente
            ? AppResponseMessages.DocumentLabels.SenderGuide
            : AppResponseMessages.DocumentLabels.CarrierGuide;
        var numero = $"{guia.Serie}-{guia.Numero:00000000}";
        if (ticket)
        {
            columna.Item().AlignCenter().Text(empresa.RazonSocial).Bold();
            columna.Item().AlignCenter().Text($"RUC {empresa.Ruc}");
            columna.Item().AlignCenter().Text(empresa.Direccion).FontSize(6.5f);
            columna.Item().AlignCenter().Text(titulo).Bold();
            columna.Item().AlignCenter().Text(numero).Bold();
            return;
        }

        columna.Item().Row(fila =>
        {
            fila.RelativeItem(3).Column(datos =>
            {
                datos.Item().Text(empresa.RazonSocial).FontSize(12).Bold();
                if (!string.IsNullOrWhiteSpace(empresa.NombreComercial))
                {
                    datos.Item().Text(empresa.NombreComercial);
                }

                datos.Item().Text(empresa.Direccion);
                datos.Item().Text($"{empresa.Distrito} - {empresa.Provincia} - {empresa.Departamento}");
            });
            fila.RelativeItem(2).Border(0.8f).Padding(6).Column(caja =>
            {
                caja.Item().AlignCenter().Text($"RUC {empresa.Ruc}").Bold();
                caja.Item().AlignCenter().Text(titulo).Bold().FontSize(10);
                caja.Item().AlignCenter().Text(numero).Bold().FontSize(11);
            });
        });
    }

    private static void Seccion(ColumnDescriptor columna, string titulo, Action<ColumnDescriptor> contenido)
    {
        columna.Item().Column(seccion =>
        {
            seccion.Spacing(1);
            seccion.Item().Text(titulo).Bold();
            contenido(seccion);
        });
    }

    private static void Dato(ColumnDescriptor columna, string etiqueta, string valor)
    {
        columna.Item().Text(texto =>
        {
            texto.Span($"{etiqueta}: ").SemiBold();
            texto.Span(valor ?? string.Empty);
        });
    }

    private static string Documento(string tipo, string numero)
    {
        var nombre = tipo is not null && Documentos.TryGetValue(tipo, out var texto) ? texto : "Doc.";
        return $"{nombre} {numero}";
    }

    private static string Punto(string direccion, string ubigeo, string establecimiento)
    {
        var texto = $"{direccion} (ubigeo {ubigeo})";
        return string.IsNullOrWhiteSpace(establecimiento) ? texto : $"{texto} · establecimiento {establecimiento}";
    }

    private static byte[] Qr(GuiaRemision guia, Empresa empresa)
    {
        var contenido = !string.IsNullOrWhiteSpace(guia.EnlaceQr)
            ? guia.EnlaceQr
            : string.Join('|', empresa.Ruc, ((byte)guia.Tipo).ToString("00", CultureInfo.InvariantCulture), guia.Serie, guia.Numero.ToString(CultureInfo.InvariantCulture), guia.FechaInicioTraslado.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), guia.CodigoHash ?? string.Empty) + "|";
        using var datos = QRCodeGenerator.GenerateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(datos).GetGraphic(8);
    }
}