using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>
/// Archivo de reemplazo de la propuesta del RVIE (SIRE): nombre, 33 campos por línea, notas en negativo, anulados en
/// cero y sin los comprobantes que SUNAT no aceptó.
/// </summary>
[TestFixture]
public class RegistroVentasSireTests
{
    private const string Ruc = "20123456786";

    private static readonly DateOnly Enero = new(2027, 1, 1);

    /// <summary>Nombre: LE + RUC + AAAAMM00 + 140400 + 02 + operación, contenido, moneda y generador.</summary>
    [Test]
    public void El_nombre_sigue_la_estructura_de_SUNAT()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(RegistroVentasSire.NombreArchivo(Ruc, Enero, true), Is.EqualTo("LE2012345678620270100140400021112.txt"));
            Assert.That(RegistroVentasSire.NombreArchivo(Ruc, Enero, false), Is.EqualTo("LE2012345678620270100140400021012.txt"));
        }
    }

    /// <summary>Una factura aceptada lleva 33 campos con sus importes.</summary>
    [Test]
    public void La_factura_lleva_los_33_campos()
    {
        var linea = Lineas(Fila("01", "F001", 5, EstadoComprobante.Aceptado)).Single();
        var campos = linea.Split('|');

        using (Assert.EnterMultipleScope())
        {
            Assert.That(campos, Has.Length.EqualTo(34), "33 campos y la barra final.");
            Assert.That(campos[0..9], Is.EqualTo([Ruc, "EMPRESA DE PRUEBA S.A.C.", "202701", "", "15/01/2027", "", "01", "F001", "5"]));
            Assert.That(campos[10..13], Is.EqualTo(["6", "20987654326", "CLIENTE S.A."]));
            Assert.That(campos[14], Is.EqualTo("100.00"));
            Assert.That(campos[16], Is.EqualTo("18.00"));
            Assert.That(campos[25], Is.EqualTo("118.00"));
            Assert.That(campos[26], Is.EqualTo("PEN"));
            Assert.That(campos[27], Is.Empty);
        }
    }

    /// <summary>La nota de crédito va en negativo y con el comprobante que modifica.</summary>
    [Test]
    public void La_nota_de_credito_va_en_negativo_con_su_referencia()
    {
        var nota = Fila("07", "F001", 2, EstadoComprobante.Aceptado) with
        {
            ModificadoTipo = "01",
            ModificadoSerie = "F001",
            ModificadoNumero = 5,
            ModificadoFecha = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Unspecified)
        };
        var campos = Lineas(nota).Single().Split('|');

        using (Assert.EnterMultipleScope())
        {
            Assert.That(campos[14], Is.EqualTo("-100.00"));
            Assert.That(campos[25], Is.EqualTo("-118.00"));
            Assert.That(campos[28..32], Is.EqualTo(["10/01/2027", "01", "F001", "5"]));
        }
    }

    /// <summary>El anulado va con importes en cero; el rechazado y el pendiente no se anotan.</summary>
    [Test]
    public void Anulado_en_cero_y_sin_rechazados_ni_pendientes()
    {
        var lineas = Lineas(
            Fila("01", "F001", 1, EstadoComprobante.Anulado),
            Fila("01", "F001", 2, EstadoComprobante.Rechazado),
            Fila("01", "F001", 3, EstadoComprobante.PendienteEnvio));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lineas, Has.Length.EqualTo(1));
            Assert.That(lineas[0].Split('|')[25], Is.EqualTo("0.00"));
        }
    }

    /// <summary>En dólares se informa el tipo de cambio con tres decimales; la boleta sin cliente deja vacíos sus datos.</summary>
    [Test]
    public void Moneda_extranjera_y_boleta_sin_cliente()
    {
        var dolares = Fila("01", "F001", 7, EstadoComprobante.Aceptado) with { Moneda = "USD", TipoCambio = 3.75m };
        var boleta = Fila("03", "B001", 9, EstadoComprobante.Aceptado) with { ClienteTipoDocumento = "0", ClienteNumeroDocumento = "-", ClienteNombre = "CLIENTES VARIOS" };
        var lineas = Lineas(dolares, boleta);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lineas[0].Split('|')[27], Is.EqualTo("3.750"));
            Assert.That(lineas[1].Split('|')[10..13], Is.EqualTo(["", "", ""]));
        }
    }

    private static string[] Lineas(params FilaRegistroVentas[] filas)
    {
        return RegistroVentasSire.Generar(Ruc, "EMPRESA DE PRUEBA S.A.C.", Enero, filas)
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    private static FilaRegistroVentas Fila(string tipo, string serie, int numero, EstadoComprobante estado)
    {
        return new FilaRegistroVentas(tipo, serie, numero, new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified), "6", "20987654326", "CLIENTE S.A.",
            0m, 100m, 18m, 0m, 0m, 0m, 118m, "PEN", null, estado, null, null, null, null);
    }
}