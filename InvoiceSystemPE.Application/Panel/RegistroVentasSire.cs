using System.Globalization;
using System.Text;

using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>
/// Archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (RVIE) del SIRE, según el
/// Anexo N.º 3 de la R.S. 112-2021/SUNAT: texto plano UTF-8, un comprobante por línea y los campos 1 a 33 separados
/// por "|". Los campos 34 a 40 los completa SUNAT y los de libre utilización no se envían.
/// </summary>
public static class RegistroVentasSire
{
    /// <summary>
    /// Código del libro: Registro de Ventas e Ingresos.
    /// </summary>
    public const string CodigoLibro = "140400";

    /// <summary>
    /// Oportunidad: el archivo reemplaza la propuesta.
    /// </summary>
    public const string OportunidadReemplazo = "02";

    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    /// <summary>
    /// Estados que se anotan: los comprobantes aceptados por SUNAT y los anulados (estos, con importes en cero).
    /// </summary>
    /// <param name="estado">Estado del comprobante.</param>
    /// <returns>True si el comprobante va en el registro.</returns>
    public static bool SeAnota(EstadoComprobante estado)
    {
        return estado is EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones or EstadoComprobante.Anulado;
    }

    /// <summary>
    /// Nombre del archivo: LE + RUC + AAAAMM00 + 140400 + 02 + operación (1) + contenido (1 con datos, 0 sin datos)
    /// + moneda (1 soles) + generado por el SIRE (2).
    /// </summary>
    /// <param name="ruc">RUC del generador.</param>
    /// <param name="periodo">Cualquier día del mes del registro.</param>
    /// <param name="conDatos">Si el archivo tiene comprobantes.</param>
    /// <returns>Nombre con extensión .txt.</returns>
    public static string NombreArchivo(string ruc, DateOnly periodo, bool conDatos)
    {
        return $"LE{ruc}{periodo:yyyyMM}00{CodigoLibro}{OportunidadReemplazo}1{(conDatos ? '1' : '0')}12.txt";
    }

    /// <summary>
    /// Genera el contenido del archivo.
    /// </summary>
    /// <param name="ruc">RUC del generador.</param>
    /// <param name="razonSocial">Razón social del generador.</param>
    /// <param name="periodo">Cualquier día del mes del registro.</param>
    /// <param name="filas">Comprobantes del período (se anotan solo los aceptados y los anulados).</param>
    /// <returns>Texto del archivo.</returns>
    public static string Generar(string ruc, string razonSocial, DateOnly periodo, IEnumerable<FilaRegistroVentas> filas)
    {
        ArgumentNullException.ThrowIfNull(filas);
        var contenido = new StringBuilder();
        foreach (var fila in filas.Where(f => SeAnota(f.Estado)))
        {
            contenido.Append(Linea(ruc, razonSocial, periodo, fila)).Append("\r\n");
        }

        return contenido.ToString();
    }

    private static string Linea(string ruc, string razonSocial, DateOnly periodo, FilaRegistroVentas f)
    {
        var anulado = f.Estado == EstadoComprobante.Anulado;
        var signo = f.TipoDocumento == TipoDocumento.NotaCredito ? -1m : 1m;
        var esNota = f.TipoDocumento is TipoDocumento.NotaCredito or TipoDocumento.NotaDebito;
        var sinCliente = f.ClienteTipoDocumento == TipoDocumentoIdentidad.SinDocumento;
        string Importe(decimal valor) => anulado ? "0.00" : (valor * signo).ToString("0.00", Cultura);

        string[] campos =
        [
            ruc,                                                                    // 1 RUC
            Texto(razonSocial),                                                     // 2 Razón social
            periodo.ToString("yyyyMM", Cultura),                                    // 3 Periodo
            string.Empty,                                                           // 4 CAR (lo asigna SUNAT)
            f.FechaEmision.ToString("dd/MM/yyyy", Cultura),                         // 5 Fecha de emisión
            string.Empty,                                                           // 6 Vencimiento (solo tipo 14)
            f.TipoDocumento,                                                        // 7 Tipo de comprobante
            f.Serie,                                                                // 8 Serie
            f.Numero.ToString(Cultura),                                             // 9 Número
            string.Empty,                                                           // 10 Número final (rangos)
            sinCliente ? string.Empty : f.ClienteTipoDocumento,                     // 11 Tipo de documento del cliente
            sinCliente ? string.Empty : f.ClienteNumeroDocumento,                   // 12 Documento del cliente
            sinCliente ? string.Empty : Texto(f.ClienteNombre),                     // 13 Cliente
            Importe(f.Exportacion),                                                 // 14 Exportación
            Importe(f.BaseGravada),                                                 // 15 Base imponible gravada
            "0.00",                                                                 // 16 Descuento de la base
            Importe(f.Igv),                                                         // 17 IGV
            "0.00",                                                                 // 18 Descuento del IGV
            Importe(f.Exonerado),                                                   // 19 Exonerado
            Importe(f.Inafecto),                                                    // 20 Inafecto
            "0.00",                                                                 // 21 ISC
            "0.00",                                                                 // 22 Base IVAP
            "0.00",                                                                 // 23 IVAP
            Importe(f.Icbper),                                                      // 24 ICBPER
            "0.00",                                                                 // 25 Otros tributos
            Importe(f.Total),                                                       // 26 Importe total
            f.Moneda,                                                               // 27 Moneda
            f.Moneda == Moneda.Soles || f.TipoCambio is null ? string.Empty : f.TipoCambio.Value.ToString("0.000", Cultura), // 28 Tipo de cambio
            esNota && f.ModificadoFecha is { } fecha ? fecha.ToString("dd/MM/yyyy", Cultura) : string.Empty, // 29 Fecha del modificado
            esNota ? f.ModificadoTipo ?? string.Empty : string.Empty,               // 30 Tipo del modificado
            esNota ? f.ModificadoSerie ?? string.Empty : string.Empty,              // 31 Serie del modificado
            esNota ? f.ModificadoNumero?.ToString(Cultura) ?? string.Empty : string.Empty, // 32 Número del modificado
            string.Empty                                                            // 33 Contrato (consorcios)
        ];

        return string.Join('|', campos) + "|";
    }

    private static string Texto(string valor)
    {
        return (valor ?? string.Empty).Replace('|', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}