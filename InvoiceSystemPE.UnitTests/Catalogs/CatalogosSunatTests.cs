using InvoiceSystemPE.Common.Catalogs;
using System.Reflection;

namespace InvoiceSystemPE.UnitTests.Catalogs;

[TestFixture]
public class CatalogosSunatTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Carga_los_catalogos_del_anexo_8()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CatalogosSunat.Todos, Has.Count.GreaterThanOrEqualTo(30));
            Assert.That(CatalogosSunat.Fuente, Does.Contain("Reglas de validación"));
            Assert.That(CatalogosSunat.Todos.All(c => c.Items.Count > 0), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="catalogo">Valor de entrada 'catalogo'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("01", "01", "Factura")]
    [TestCase("01", "03", "Boleta de venta")]
    [TestCase("06", "1", "Documento Nacional de Identidad")]
    [TestCase("07", "10", "Gravado - Operación Onerosa")]
    [TestCase("19", "3", "Anulado")]
    public void Devuelve_la_descripcion_oficial(string catalogo, string codigo, string esperado)
    {
        Assert.That(CatalogosSunat.Descripcion(catalogo, codigo), Is.EqualTo(esperado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Un_codigo_inexistente_no_es_valido()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CatalogosSunat.Existe("07", "99"), Is.False);
            Assert.That(CatalogosSunat.Existe("07", null), Is.False);
            Assert.That(CatalogosSunat.Existe("XX", "10"), Is.False);
            Assert.That(() => CatalogosSunat.Obtener("XX"), Throws.TypeOf<KeyNotFoundException>());
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void No_hay_codigos_repetidos_dentro_de_un_catalogo()
    {
        var repetidos = CatalogosSunat.Todos
            .SelectMany(c => c.Items.GroupBy(i => i.Codigo).Where(g => g.Count() > 1).Select(g => $"{c.Numero}/{g.Key}"))
            .ToList();

        Assert.That(repetidos, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Respeta_las_fechas_de_vigencia()
    {
        var antes = new DateOnly(2026, 12, 31);
        var desde = new DateOnly(2027, 1, 1);

        using (Assert.EnterMultipleScope())
        {
            // Nota de débito por penalidades (13): recién desde 2027.
            Assert.That(CatalogosSunat.EsValido("10", MotivoNotaDebito.Penalidades, antes), Is.False);
            Assert.That(CatalogosSunat.EsValido("10", MotivoNotaDebito.Penalidades, desde), Is.True);
            // Resumen diario: "05 Gratuitas" se reemplaza por 06-09 en 2027.
            Assert.That(CatalogosSunat.EsValido("11", "05", antes), Is.True);
            Assert.That(CatalogosSunat.EsValido("11", "05", desde), Is.False);
            Assert.That(CatalogosSunat.EsValido("11", "06", desde), Is.True);
            // Un código sin fechas siempre es válido.
            Assert.That(CatalogosSunat.EsValido("07", "10", antes), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Toda_constante_de_codigo_existe_en_su_catalogo_oficial()
    {
        // Monedas y unidades remiten a normas internacionales (ISO 4217, UN/ECE), no al Anexo 8.
        string[] externos = [Moneda.Catalogo, UnidadMedida.Catalogo];

        var faltantes = typeof(TipoDocumento).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true, Namespace: "InvoiceSystemPE.Common.Catalogs" })
            .Select(t => (Tipo: t, Catalogo: t.GetField("Catalogo")?.GetRawConstantValue() as string))
            .Where(x => x.Catalogo is not null && !externos.Contains(x.Catalogo))
            .SelectMany(x => x.Tipo.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f is { IsLiteral: true, Name: not "Catalogo" })
                .Select(f => (x.Catalogo, Nombre: $"{x.Tipo.Name}.{f.Name}", Codigo: (string)f.GetRawConstantValue())))
            .Where(x => !CatalogosSunat.Existe(x.Catalogo, x.Codigo))
            .Select(x => $"{x.Nombre} = \"{x.Codigo}\" no está en el catálogo {x.Catalogo}")
            .ToList();

        Assert.That(faltantes, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_afectacion_del_igv_indica_su_tributo()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TipoAfectacionIgv.TributoOneroso(TipoAfectacionIgv.Gravado), Is.EqualTo(Tributo.Igv));
            Assert.That(TipoAfectacionIgv.TributoOneroso(TipoAfectacionIgv.Exonerado), Is.EqualTo(Tributo.Exonerado));
            Assert.That(TipoAfectacionIgv.TributoOneroso(TipoAfectacionIgv.Inafecto), Is.EqualTo(Tributo.Inafecto));
            Assert.That(TipoAfectacionIgv.EsGratuita("11"), Is.True);
            Assert.That(TipoAfectacionIgv.EsGratuita(TipoAfectacionIgv.Gravado), Is.False);
            Assert.That(TipoAfectacionIgv.EsGravado("17"), Is.True);
            Assert.That(TipoAfectacionIgv.EsGratuita("37"), Is.True);
            Assert.That(TipoAfectacionIgv.EsGratuita("20"), Is.False);
            Assert.That(TipoAfectacionIgv.EsGratuita("40"), Is.False);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_nombre_y_el_codigo_internacional_de_cada_tributo_coinciden_con_el_catalogo_05()
    {
        var diferencias = CatalogosSunat.Obtener(Tributo.Catalogo).Items
            .Where(i => Tributo.Nombre(i.Codigo) != i.Extras["Nombre"]
                        || Tributo.CodigoInternacional(i.Codigo) != i.Extras["Código internacional"])
            .Select(i => i.Codigo)
            .ToList();

        Assert.That(diferencias, Is.Empty);
    }
}