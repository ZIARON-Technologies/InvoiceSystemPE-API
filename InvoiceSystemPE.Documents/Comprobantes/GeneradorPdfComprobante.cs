using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace InvoiceSystemPE.Documents.Comprobantes;

/// <summary>
/// Representación impresa A4 o ticket de 80 mm de un comprobante electrónico. Las dos llevan lo mismo (emisor, cliente,
/// ítems, totales, monto en letras, QR, hash y leyenda), con el diseño de cada formato.
/// </summary>
public sealed class GeneradorPdfComprobante : IGeneradorPdfComprobante
{
    /// <summary>Color de los bordes y separadores.</summary>
    private static readonly Color Linea = Colors.Grey.Lighten1;

    /// <summary>Fondo de la cabecera de la tabla y del recuadro del número.</summary>
    private static readonly Color Fondo = Colors.Grey.Lighten4;

    /// <summary>Color del texto secundario.</summary>
    private static readonly Color Suave = Colors.Grey.Darken2;

    /// <inheritdoc />
    public byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato, byte[] logo = null)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(empresa);
        var ticket = formato == FormatoPdfComprobante.Ticket;

        return Document.Create(documento => documento.Page(pagina =>
        {
            if (ticket)
            {
                pagina.ContinuousSize(80, Unit.Millimetre);
                pagina.Margin(4, Unit.Millimetre);
                pagina.DefaultTextStyle(x => x.FontSize(8));
                pagina.Content().Element(c => Ticket(c, comprobante, empresa, logo));
            }
            else
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(14, Unit.Millimetre);
                pagina.DefaultTextStyle(x => x.FontSize(9.5f));
                pagina.Content().Element(c => A4(c, comprobante, empresa, logo));
            }
        })).GeneratePdf();
    }

    /// <summary>Formato A4: emisor a la izquierda y recuadro con RUC, tipo y número a la derecha.</summary>
    /// <param name="contenedor">Contenido de la página.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="empresa">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
#pragma warning disable S3776
    private static void A4(IContainer contenedor, Comprobante c, Empresa empresa, byte[] logo)
#pragma warning restore S3776
    {
        contenedor.Column(columna =>
        {
            columna.Spacing(14);
            columna.Item().Row(fila =>
            {
                // A la izquierda, logo y datos del emisor; a la derecha, el recuadro del RUC con la misma altura y su
                // contenido centrado, sea cual sea la forma del logo.
                fila.RelativeItem().PaddingRight(14).AlignMiddle().Element(e => EmisorA4(e, empresa, logo));
                fila.ConstantItem(190).Border(1).BorderColor(Linea).Background(Fondo).Padding(10).AlignMiddle().Column(recuadro =>
                {
                    recuadro.Spacing(3);
                    recuadro.Item().AlignCenter().Text($"{AppResponseMessages.DocumentLabels.RucShort} {empresa.Ruc}").Bold().FontSize(11);
                    recuadro.Item().AlignCenter().Text(Nombre(c.TipoDocumento).ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(11);
                    recuadro.Item().AlignCenter().Text(SerieNumero(c)).Bold().FontSize(13);
                });
            });

            columna.Item().Border(1).BorderColor(Linea).Padding(10).Row(fila =>
            {
                fila.RelativeItem(3).Column(cliente =>
                {
                    cliente.Spacing(3);
                    Dato(cliente, AppResponseMessages.DocumentLabels.Client, c.ClienteNombre);
                    if (TieneDocumento(c))
                    {
                        Dato(cliente, TipoDocumentoCliente(c.ClienteTipoDocumento), c.ClienteNumeroDocumento);
                    }

                    if (!string.IsNullOrWhiteSpace(c.ClienteDireccion))
                    {
                        Dato(cliente, AppResponseMessages.DocumentLabels.Address, c.ClienteDireccion);
                    }

                    if (DocumentoModificado(c) is { } modificado)
                    {
                        Dato(cliente, AppResponseMessages.DocumentLabels.ModifiedDocument, modificado);
                        Dato(cliente, AppResponseMessages.DocumentLabels.Reason, $"{c.MotivoCodigo} - {c.MotivoDescripcion}");
                    }
                });
                fila.RelativeItem(2).PaddingLeft(10).Column(datos =>
                {
                    datos.Spacing(3);
                    Dato(datos, AppResponseMessages.DocumentLabels.IssueDate, c.FechaEmision.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                    if (c.FechaVencimiento is { } vence)
                    {
                        Dato(datos, AppResponseMessages.DocumentLabels.DueDate, vence.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                    }

                    Dato(datos, AppResponseMessages.DocumentLabels.Currency, c.Moneda == Moneda.Soles ? AppResponseMessages.DocumentLabels.Soles : AppResponseMessages.DocumentLabels.Dollars);
                    if (c.TipoDocumento is TipoDocumento.Factura or TipoDocumento.Boleta)
                    {
                        Dato(datos, AppResponseMessages.DocumentLabels.PaymentMethod, c.FormaPago == Common.Enums.FormaPago.Credito ? AppResponseMessages.DocumentLabels.Credit : AppResponseMessages.DocumentLabels.Cash);
                    }
                });
            });

            // La columna "Desc." solo aparece si algún ítem tiene descuento; el precio unitario es el de lista (antes del
            // descuento) y el total de la línea, lo que se cobra.
            var conDescuento = c.Items.Any(i => i.Descuento > 0);
            columna.Item().Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.ConstantColumn(45);
                    columnas.ConstantColumn(38);
                    columnas.RelativeColumn();
                    columnas.ConstantColumn(70);
                    if (conDescuento)
                    {
                        columnas.ConstantColumn(60);
                    }

                    columnas.ConstantColumn(75);
                });
                tabla.Header(cabecera =>
                {
                    cabecera.Cell().Element(Cabecera).AlignRight().Text(AppResponseMessages.DocumentLabels.QuantityShort).Bold();
                    cabecera.Cell().Element(Cabecera).AlignCenter().Text(AppResponseMessages.DocumentLabels.UnitShort).Bold();
                    cabecera.Cell().Element(Cabecera).Text(AppResponseMessages.DocumentLabels.Description).Bold();
                    cabecera.Cell().Element(Cabecera).AlignRight().Text(AppResponseMessages.DocumentLabels.UnitPrice).Bold();
                    if (conDescuento)
                    {
                        cabecera.Cell().Element(Cabecera).AlignRight().Text(AppResponseMessages.DocumentLabels.DiscountShort).Bold();
                    }

                    cabecera.Cell().Element(Cabecera).AlignRight().Text(AppResponseMessages.DocumentLabels.Total).Bold();
                });
                foreach (var item in c.Items.OrderBy(x => x.Orden))
                {
                    tabla.Cell().Element(Celda).AlignRight().Text(Cantidad(item.Cantidad));
                    tabla.Cell().Element(Celda).AlignCenter().Text(item.UnidadMedida);
                    tabla.Cell().Element(Celda).Text(item.Descripcion);
                    tabla.Cell().Element(Celda).AlignRight().Text(Numero(ImportesItem.PrecioLista(item)));
                    if (conDescuento)
                    {
                        var descuento = ImportesItem.DescuentoConIgv(item);
                        tabla.Cell().Element(Celda).AlignRight().Text(descuento > 0 ? $"-{Numero(descuento)}" : string.Empty);
                    }

                    tabla.Cell().Element(Celda).AlignRight().Text(Numero(item.Total));
                }
            });

            columna.Item().Row(fila =>
            {
                fila.RelativeItem().PaddingRight(16).Column(izquierda =>
                {
                    izquierda.Spacing(3);
                    izquierda.Item().Text(t =>
                    {
                        t.Span(AppResponseMessages.DocumentLabels.AmountInWords + " ").Bold();
                        t.Span(c.MontoEnLetras);
                    });
                    Cuotas(izquierda, c);
                    Leyendas(izquierda, c, 8);
                });
                fila.ConstantItem(210).Border(1).BorderColor(Linea).Padding(10).Column(totales => Totales(totales, c, 10.5f));
            });

            columna.Item().PaddingTop(16).AlignCenter().Column(pie => Pie(pie, c, empresa, 120));
        });
    }

    /// <summary>
    /// Logo y datos del emisor en el A4. Un logo horizontal (más de 1,8 veces más ancho que alto) va encima de los datos,
    /// con más ancho; uno cuadrado o vertical va al costado, para no estirar la cabecera.
    /// </summary>
    /// <param name="contenedor">Espacio de la izquierda de la cabecera.</param>
    /// <param name="empresa">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
    private static void EmisorA4(IContainer contenedor, Empresa empresa, byte[] logo)
    {
        if (logo is not null && ProporcionImagen.Leer(logo) > 1.8)
        {
            contenedor.Column(columna =>
            {
                columna.Spacing(8);
                columna.Item().AlignLeft().MaxWidth(220).MaxHeight(50).Image(logo).FitArea();
                columna.Item().Element(e => DatosEmisorA4(e, empresa));
            });
            return;
        }

        contenedor.Row(fila =>
        {
            if (logo is not null)
            {
                fila.AutoItem().PaddingRight(14).AlignMiddle().MaxWidth(110).MaxHeight(70).Image(logo).FitArea();
            }

            fila.RelativeItem().AlignMiddle().Element(e => DatosEmisorA4(e, empresa));
        });
    }

    /// <summary>Razón social, nombre comercial, dirección y contactos del emisor en el A4.</summary>
    /// <param name="contenedor">Espacio de los datos.</param>
    /// <param name="empresa">Emisor.</param>
    private static void DatosEmisorA4(IContainer contenedor, Empresa empresa)
    {
        contenedor.Column(emisor =>
        {
            emisor.Spacing(1.5f);
            emisor.Item().PaddingBottom(2).Text(empresa.RazonSocial).Bold().FontSize(13);
            if (!string.IsNullOrWhiteSpace(empresa.NombreComercial) && empresa.NombreComercial != empresa.RazonSocial)
            {
                emisor.Item().Text(empresa.NombreComercial).FontColor(Suave);
            }

            emisor.Item().Text(DireccionEmisor(empresa)).FontColor(Suave);
            foreach (var contacto in Contactos(empresa))
            {
                emisor.Item().Text(contacto).FontColor(Suave);
            }
        });
    }

    /// <summary>Formato ticket de 80 mm: centrado y en una sola columna.</summary>
    /// <param name="contenedor">Contenido de la página.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="empresa">Emisor.</param>
    /// <param name="logo">Logo de la empresa o <c>null</c>.</param>
#pragma warning disable S3776
    private static void Ticket(IContainer contenedor, Comprobante c, Empresa empresa, byte[] logo)
#pragma warning restore S3776
    {
        // Entre grupos hay aire (Spacing del contenedor); dentro de cada grupo, las líneas van juntas pero legibles.
        contenedor.Column(columna =>
        {
            columna.Spacing(7);
            if (logo is not null)
            {
                // En el ticket va centrado arriba, hasta 56 × 18 mm (las tiqueteras imprimen en blanco y negro).
                // MaxWidth (no Width) deja que el recuadro tome el ancho real de la imagen, así AlignCenter la centra.
                columna.Item().AlignCenter().MaxWidth(56, Unit.Millimetre).MaxHeight(18, Unit.Millimetre).Image(logo).FitArea();
            }

            columna.Item().AlignCenter().Column(emisor =>
            {
                emisor.Spacing(1.5f);
                emisor.Item().AlignCenter().Text(empresa.RazonSocial).Bold().FontSize(10);
                if (!string.IsNullOrWhiteSpace(empresa.NombreComercial) && empresa.NombreComercial != empresa.RazonSocial)
                {
                    emisor.Item().AlignCenter().Text(empresa.NombreComercial);
                }

                emisor.Item().AlignCenter().Text($"{AppResponseMessages.DocumentLabels.RucShort} {empresa.Ruc}").Bold();
                emisor.Item().AlignCenter().Text(DireccionEmisor(empresa)).FontSize(7).FontColor(Suave);
                foreach (var contacto in Contactos(empresa))
                {
                    emisor.Item().AlignCenter().Text(contacto).FontSize(7).FontColor(Suave);
                }
            });

            columna.Item().BorderTop(0.6f).BorderBottom(0.6f).BorderColor(Linea).PaddingVertical(5).Column(documento =>
            {
                documento.Spacing(1);
                documento.Item().AlignCenter().Text(Nombre(c.TipoDocumento).ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(9);
                documento.Item().AlignCenter().Text(SerieNumero(c)).Bold().FontSize(10);
            });

            columna.Item().Column(datos =>
            {
                datos.Spacing(2);
                Dato(datos, AppResponseMessages.DocumentLabels.IssueDate, c.FechaEmision.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
                Dato(datos, AppResponseMessages.DocumentLabels.Client, c.ClienteNombre);
                if (TieneDocumento(c))
                {
                    Dato(datos, TipoDocumentoCliente(c.ClienteTipoDocumento), c.ClienteNumeroDocumento);
                }

                if (!string.IsNullOrWhiteSpace(c.ClienteDireccion))
                {
                    Dato(datos, AppResponseMessages.DocumentLabels.Address, c.ClienteDireccion);
                }

                if (DocumentoModificado(c) is { } modificado)
                {
                    Dato(datos, AppResponseMessages.DocumentLabels.ModifiedDocument, modificado);
                    Dato(datos, AppResponseMessages.DocumentLabels.Reason, $"{c.MotivoCodigo} - {c.MotivoDescripcion}");
                }

                if (c.TipoDocumento is TipoDocumento.Factura or TipoDocumento.Boleta)
                {
                    Dato(datos, AppResponseMessages.DocumentLabels.PaymentMethod, c.FormaPago == Common.Enums.FormaPago.Credito ? AppResponseMessages.DocumentLabels.Credit : AppResponseMessages.DocumentLabels.Cash);
                }
            });

            // Ticket compacto: una línea por ítem (cantidad, descripción e importe antes del descuento). Debajo, solo si
            // hace falta, "2 x 10.00" y la línea del descuento; la descripción larga pasa a la siguiente fila.
            var items = c.Items.OrderBy(x => x.Orden).ToList();
            columna.Item().Column(detalle =>
            {
                detalle.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(columnas =>
                    {
                        columnas.ConstantColumn(26);
                        columnas.RelativeColumn();
                        columnas.ConstantColumn(44);
                    });
                    tabla.Header(cabecera =>
                    {
                        cabecera.Cell().Element(CabeceraTicket).AlignRight().Text(AppResponseMessages.DocumentLabels.QuantityShort).Bold();
                        cabecera.Cell().Element(CabeceraTicket).PaddingLeft(4).Text(AppResponseMessages.DocumentLabels.Description).Bold();
                        cabecera.Cell().Element(CabeceraTicket).AlignRight().Text(AppResponseMessages.DocumentLabels.Total).Bold();
                    });
                    foreach (var item in items)
                    {
                        ItemTicket(tabla, item);
                    }
                });
                detalle.Item().PaddingTop(3).Text($"{AppResponseMessages.DocumentLabels.ItemCount} {items.Count}").FontSize(7).FontColor(Suave);
            });

            columna.Item().Column(totales => Totales(totales, c, 9));

            columna.Item().BorderTop(0.6f).BorderColor(Linea).PaddingTop(5).Column(cierre =>
            {
                cierre.Spacing(2);
                cierre.Item().Text(t =>
                {
                    t.Span(AppResponseMessages.DocumentLabels.AmountInWords + " ").Bold();
                    t.Span(c.MontoEnLetras);
                });
                Cuotas(cierre, c);
                Leyendas(cierre, c, 7);
            });

            columna.Item().PaddingTop(3).AlignCenter().Column(pie => Pie(pie, c, empresa, 105));
        });
    }

    /// <summary>
    /// Un ítem del ticket compacto: cantidad, descripción e importe antes del descuento en una línea; debajo, si la
    /// cantidad no es 1, "2 x 10.00", y si tiene descuento, su línea con el importe en negativo.
    /// </summary>
    /// <param name="tabla">Tabla de ítems del ticket.</param>
    /// <param name="item">Ítem.</param>
    private static void ItemTicket(TableDescriptor tabla, ComprobanteItem item)
    {
        var descuento = ImportesItem.DescuentoConIgv(item);
        var detalle = item.Cantidad != 1 || descuento > 0;
        tabla.Cell().Element(detalle ? CeldaTicketSinBorde : CeldaTicket).AlignRight().Text(Cantidad(item.Cantidad));
        tabla.Cell().Element(detalle ? CeldaTicketSinBorde : CeldaTicket).PaddingLeft(4).Text(item.Descripcion);
        tabla.Cell().Element(detalle ? CeldaTicketSinBorde : CeldaTicket).AlignRight().Text(Numero(item.Total + descuento));
        if (!detalle)
        {
            return;
        }

        tabla.Cell().Element(CeldaTicketDetalle);
        tabla.Cell().Element(CeldaTicketDetalle).PaddingLeft(4).Column(lineas =>
        {
            if (item.Cantidad != 1)
            {
                lineas.Item().Text($"{Cantidad(item.Cantidad)} x {Numero(ImportesItem.PrecioLista(item))}").FontSize(7).FontColor(Suave);
            }

            if (descuento > 0)
            {
                lineas.Item().Text(AppResponseMessages.DocumentLabels.ItemDiscount).FontSize(7).FontColor(Suave);
            }
        });
        tabla.Cell().Element(CeldaTicketDetalle).AlignBottom().AlignRight().Text(descuento > 0 ? $"-{Numero(descuento)}" : string.Empty).FontSize(7).FontColor(Suave);
    }

    /// <summary>Totales por tipo de operación, impuestos y total a pagar (solo las líneas con importe).</summary>
    /// <param name="columna">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="tamanoTotal">Tamaño de letra del total.</param>
    private static void Totales(ColumnDescriptor columna, Comprobante c, float tamanoTotal)
    {
        columna.Spacing(2.5f);
        var simbolo = Simbolo(c.Moneda);
        void Linea(string etiqueta, decimal monto, bool siempre = false)
        {
            if (siempre || monto != 0)
            {
                columna.Item().Row(fila =>
                {
                    fila.RelativeItem().Text(etiqueta);
                    fila.AutoItem().Text($"{simbolo} {Numero(monto)}");
                });
            }
        }

        // Descuentos de los ítems con IGV (lo que el cliente dejó de pagar), antes de las bases imponibles.
        var descuentosItems = c.Items.Sum(ImportesItem.DescuentoConIgv);
        if (descuentosItems > 0)
        {
            columna.Item().Row(fila =>
            {
                fila.RelativeItem().Text(AppResponseMessages.DocumentLabels.TotalDiscounts);
                fila.AutoItem().Text($"-{simbolo} {Numero(descuentosItems)}");
            });
        }

        Linea(AppResponseMessages.DocumentLabels.TaxedOperations, c.TotalGravado);
        Linea(AppResponseMessages.DocumentLabels.ExemptOperations, c.TotalExonerado);
        Linea(AppResponseMessages.DocumentLabels.UnaffectedOperations, c.TotalInafecto);
        Linea(AppResponseMessages.DocumentLabels.ExportOperations, c.TotalExportacion);
        Linea(AppResponseMessages.DocumentLabels.FreeOperations, c.TotalGratuito);
        Linea(AppResponseMessages.DocumentLabels.GlobalDiscount, c.DescuentoGlobal);
        Linea(string.Format(CultureInfo.InvariantCulture, AppResponseMessages.DocumentLabels.Igv, c.PorcentajeIgv), c.TotalIgv, siempre: true);
        Linea(AppResponseMessages.DocumentLabels.Icbper, c.TotalIcbper);
        if (c.TotalAnticipos > 0)
        {
            Linea(AppResponseMessages.DocumentLabels.SalePrice, c.TotalPrecioVenta);
            Linea(AppResponseMessages.DocumentLabels.Advances, -c.TotalAnticipos);
        }

        columna.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Black).PaddingTop(5).Row(fila =>
        {
            fila.RelativeItem().Text(AppResponseMessages.DocumentLabels.Total.ToUpper(CultureInfo.CurrentCulture)).Bold().FontSize(tamanoTotal);
            fila.AutoItem().Text($"{simbolo} {Numero(c.Total)}").Bold().FontSize(tamanoTotal);
        });
    }

    /// <summary>Cuotas de una venta al crédito.</summary>
    /// <param name="columna">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    private static void Cuotas(ColumnDescriptor columna, Comprobante c)
    {
        if (c.FormaPago != Common.Enums.FormaPago.Credito || c.Cuotas.Count == 0)
        {
            return;
        }

        columna.Item().Text(AppResponseMessages.DocumentLabels.Installments).Bold();
        foreach (var cuota in c.Cuotas.OrderBy(x => x.Numero))
        {
            columna.Item().Text(string.Format(CultureInfo.InvariantCulture, AppResponseMessages.DocumentLabels.Installment, cuota.Numero, Simbolo(c.Moneda), Numero(cuota.Monto), cuota.FechaVencimiento.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>Leyendas de las operaciones (anticipo, exportación, detracción, percepción, retención) y observaciones.</summary>
    /// <param name="columna">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="tamano">Tamaño de letra.</param>
    private static void Leyendas(ColumnDescriptor columna, Comprobante c, float tamano)
    {
        foreach (var linea in Operaciones(c))
        {
            columna.Item().Text(linea).FontSize(tamano);
        }

        if (!string.IsNullOrWhiteSpace(c.Observaciones))
        {
            columna.Item().Text(t =>
            {
                t.Span(AppResponseMessages.DocumentLabels.Observations + ": ").Bold().FontSize(tamano);
                t.Span(c.Observaciones).FontSize(tamano);
            });
        }
    }

    /// <summary>QR, hash y leyenda de representación impresa, centrados.</summary>
    /// <param name="columna">Dónde se escriben.</param>
    /// <param name="c">Comprobante.</param>
    /// <param name="empresa">Emisor.</param>
    /// <param name="anchoQr">Ancho del QR en puntos.</param>
    private static void Pie(ColumnDescriptor columna, Comprobante c, Empresa empresa, float anchoQr)
    {
        columna.Spacing(2);
        columna.Item().PaddingBottom(4).AlignCenter().Width(anchoQr).Image(Qr(c, empresa));
        columna.Item().AlignCenter().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.Hash, c.CodigoHash ?? AppResponseMessages.DocumentLabels.Pending)).FontSize(7).FontColor(Suave);
        columna.Item().AlignCenter().Text(string.Format(CultureInfo.CurrentCulture, AppResponseMessages.DocumentNotices.PrintedDocument, Nombre(c.TipoDocumento))).FontSize(7.5f).Bold();
        columna.Item().AlignCenter().Text(AppResponseMessages.DocumentNotices.ConsultAtSunat).FontSize(7).FontColor(Suave);
    }

    /// <summary>Una línea "Etiqueta: valor" con la etiqueta en negrita.</summary>
    /// <param name="columna">Dónde se escribe.</param>
    /// <param name="etiqueta">Etiqueta.</param>
    /// <param name="valor">Valor.</param>
    private static void Dato(ColumnDescriptor columna, string etiqueta, string valor)
    {
        columna.Item().Text(t =>
        {
            t.Span(etiqueta + ": ").Bold();
            t.Span(valor ?? string.Empty);
        });
    }

    /// <summary>Celda de la cabecera de la tabla A4.</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer Cabecera(IContainer celda)
    {
        return celda.Background(Fondo).BorderBottom(1).BorderColor(Linea).PaddingVertical(5).PaddingHorizontal(4);
    }

    /// <summary>Celda de un ítem en la tabla A4.</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer Celda(IContainer celda)
    {
        return celda.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(4);
    }

    /// <summary>Celda de la cabecera de la tabla del ticket.</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer CabeceraTicket(IContainer celda)
    {
        return celda.BorderTop(0.6f).BorderBottom(0.6f).BorderColor(Linea).PaddingVertical(3);
    }

    /// <summary>Celda de la primera línea de un ítem del ticket que lleva detalle debajo (sin borde inferior).</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer CeldaTicketSinBorde(IContainer celda)
    {
        return celda.PaddingTop(3);
    }

    /// <summary>Celda del detalle de un ítem del ticket ("2 x 10.00", descuento), que cierra con el borde.</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer CeldaTicketDetalle(IContainer celda)
    {
        return celda.BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).PaddingBottom(3);
    }

    /// <summary>Celda de un ítem en el ticket.</summary>
    /// <param name="celda">Celda.</param>
    /// <returns>La celda con estilo.</returns>
    private static IContainer CeldaTicket(IContainer celda)
    {
        return celda.BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);
    }

    /// <summary>Dirección del emisor: "AV. LOS PINOS 123, URB. X, LIMA - LIMA - LIMA" (distrito, provincia, departamento).</summary>
    /// <param name="empresa">Emisor.</param>
    /// <returns>La dirección.</returns>
    private static string DireccionEmisor(Empresa empresa)
    {
        var ubicacion = string.Join(" - ", new[] { empresa.Distrito, empresa.Provincia, empresa.Departamento }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return string.Join(", ", new[] { empresa.Direccion, empresa.Urbanizacion, ubicacion }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    /// <summary>
    /// Teléfono, correo y web del emisor, solo los registrados y sin etiqueta, como el resto de sus datos
    /// (la cuenta de detracciones no va aquí).
    /// </summary>
    /// <param name="empresa">Emisor.</param>
    /// <returns>Los datos de contacto.</returns>
    private static List<string> Contactos(Empresa empresa)
    {
        return [.. new[] { empresa.Telefono, empresa.Correo, empresa.SitioWeb }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())];
    }

    /// <summary>Serie y número con 8 dígitos.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>"F001-00000003".</returns>
    private static string SerieNumero(Comprobante c)
    {
        return $"{c.Serie}-{c.Numero.ToString("00000000", CultureInfo.InvariantCulture)}";
    }

    /// <summary>En una nota: el comprobante que modifica.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>"F001-00000001" o <c>null</c>.</returns>
    private static string DocumentoModificado(Comprobante c)
    {
        return !string.IsNullOrWhiteSpace(c.DocModificadoSerie) && c.DocModificadoNumero is { } numero
            ? $"{c.DocModificadoSerie}-{numero.ToString("00000000", CultureInfo.InvariantCulture)}"
            : null;
    }

    /// <summary>Si el cliente tiene un documento que mostrar (no "clientes varios").</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns><c>true</c> si se muestra.</returns>
    private static bool TieneDocumento(Comprobante c)
    {
        return c.ClienteTipoDocumento != TipoDocumentoIdentidad.SinDocumento
            && !string.IsNullOrWhiteSpace(c.ClienteNumeroDocumento) && c.ClienteNumeroDocumento != "-";
    }

    /// <summary>Nombre corto del documento del cliente (RUC, DNI…), en lugar del código del catálogo 06.</summary>
    /// <param name="tipo">Código del catálogo 06.</param>
    /// <returns>El nombre corto.</returns>
    private static string TipoDocumentoCliente(string tipo)
    {
        return tipo switch
        {
            TipoDocumentoIdentidad.Ruc => AppResponseMessages.DocumentLabels.RucShort,
            TipoDocumentoIdentidad.Dni => AppResponseMessages.DocumentLabels.DniShort,
            TipoDocumentoIdentidad.CarnetExtranjeria => AppResponseMessages.DocumentLabels.ForeignCardShort,
            TipoDocumentoIdentidad.Pasaporte => AppResponseMessages.DocumentLabels.PassportShort,
            _ => AppResponseMessages.DocumentLabels.IdentityDocument
        };
    }

    /// <summary>Símbolo de la moneda.</summary>
    /// <param name="moneda">Código ISO.</param>
    /// <returns>"S/" o "US$".</returns>
    private static string Simbolo(string moneda)
    {
        return moneda == Moneda.Soles ? "S/" : "US$";
    }

    /// <summary>Importe con separador de miles y dos decimales ("1,234.50").</summary>
    /// <param name="monto">Importe.</param>
    /// <returns>El texto.</returns>
    private static string Numero(decimal monto)
    {
        return monto.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>Nombre del tipo de comprobante ("Factura electrónica").</summary>
    /// <param name="tipo">Catálogo 01.</param>
    /// <returns>El nombre.</returns>
    private static string Nombre(string tipo)
    {
        return tipo switch
        {
            TipoDocumento.Factura => AppResponseMessages.DocumentLabels.Invoice,
            TipoDocumento.Boleta => AppResponseMessages.DocumentLabels.Receipt,
            TipoDocumento.NotaCredito => AppResponseMessages.DocumentLabels.CreditNote,
            TipoDocumento.NotaDebito => AppResponseMessages.DocumentLabels.DebitNote,
            _ => AppResponseMessages.DocumentLabels.ElectronicDocument
        };
    }

    /// <summary>Cantidad sin ceros de más ("2", "1.5").</summary>
    /// <param name="cantidad">Cantidad.</param>
    /// <returns>El texto.</returns>
    private static string Cantidad(decimal cantidad)
    {
        return cantidad.ToString("0.###", CultureInfo.InvariantCulture);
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