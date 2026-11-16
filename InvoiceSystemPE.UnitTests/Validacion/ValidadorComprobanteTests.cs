using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Validacion;

namespace InvoiceSystemPE.UnitTests.Validacion;

[TestFixture]
public class ValidadorComprobanteTests
{
    private static readonly ParametrosCalculo Igv18 = new(PorcentajeIgv: 18m, IcbperPorBolsa: 0.50m);

    private static Empresa EmpresaValida() => new()
    {
        Ruc = "20123456786",
        RazonSocial = "EMPRESA DE PRUEBA S.A.C.",
        Direccion = "AV. LOS OLIVOS 123",
        Departamento = "LIMA",
        Provincia = "LIMA",
        Distrito = "MIRAFLORES",
        Ubigeo = "150122"
    };

    private static LineaVenta Linea(decimal cantidad, decimal precio, string afectacion = TipoAfectacionIgv.Gravado, string? codigoSunat = null) =>
        new(new ItemVenta(cantidad, precio, afectacion), "Producto de prueba", CodigoProductoSunat: codigoSunat);

    private static Comprobante Factura(params LineaVenta[] lineas)
    {
        var comprobante = new Comprobante
        {
            TipoDocumento = TipoDocumento.Factura,
            Serie = "F001",
            Numero = 1,
            FechaEmision = new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified),
            ClienteTipoDocumento = TipoDocumentoIdentidad.Ruc,
            ClienteNumeroDocumento = "20987654326",
            ClienteNombre = "CLIENTE DE PRUEBA S.A."
        };
        ComprobanteCalculado.Aplicar(comprobante, lineas.Length > 0 ? lineas : [Linea(1, 118.00m)], Igv18);
        return comprobante;
    }

    private static Comprobante Boleta(decimal precio = 50.00m)
    {
        var comprobante = Factura(Linea(1, precio));
        comprobante.TipoDocumento = TipoDocumento.Boleta;
        comprobante.Serie = "B001";
        comprobante.ClienteTipoDocumento = TipoDocumentoIdentidad.SinDocumento;
        comprobante.ClienteNumeroDocumento = "-";
        comprobante.ClienteNombre = "CLIENTES VARIOS";
        return comprobante;
    }

    private static List<string> Campos(Comprobante comprobante, Empresa? empresa = null) =>
        ValidadorComprobante.Validar(comprobante, empresa ?? EmpresaValida()).Select(e => e.Campo).ToList();

    [Test]
    public void Una_factura_y_una_boleta_bien_formadas_no_tienen_errores()
    {
        var mixta = Factura(
            Linea(2, 59.00m, codigoSunat: "10101502"),
            Linea(1, 50.00m, TipoAfectacionIgv.Exonerado),
            Linea(1, 10.00m, "15"));

        Assert.Multiple(() =>
        {
            Assert.That(ValidadorComprobante.Validar(Factura(), EmpresaValida()), Is.Empty);
            Assert.That(ValidadorComprobante.Validar(mixta, EmpresaValida()), Is.Empty);
            Assert.That(ValidadorComprobante.Validar(Boleta(), EmpresaValida()), Is.Empty);
        });
    }

    [Test]
    public void Devuelve_todos_los_errores_juntos_con_mensajes_para_el_usuario()
    {
        var comprobante = Factura();
        comprobante.Serie = "B001";
        comprobante.Numero = 0;
        comprobante.Moneda = "XYZ";

        var errores = ValidadorComprobante.Validar(comprobante, EmpresaValida());

        Assert.Multiple(() =>
        {
            Assert.That(errores.Select(e => e.Campo), Is.EquivalentTo(["serie", "numero", "moneda"]));
            Assert.That(errores.First(e => e.Campo == "serie").Mensaje, Does.Contain("empieza con F"));
        });
    }

    [TestCase("F001", true)]
    [TestCase("FA01", true)]
    [TestCase("B001", false)]
    [TestCase("0001", false)]
    [TestCase("F01", false)]
    [TestCase("f001", false)]
    public void La_serie_de_la_factura_empieza_con_F(string serie, bool valida)
    {
        var comprobante = Factura();
        comprobante.Serie = serie;

        Assert.That(Campos(comprobante).Contains("serie"), Is.EqualTo(!valida));
    }

    [Test]
    public void Valida_los_datos_del_emisor()
    {
        var empresa = EmpresaValida();
        empresa.Ruc = "20123456789";
        empresa.Ubigeo = "1501";
        empresa.CodigoEstablecimiento = "0";

        Assert.That(Campos(Factura(), empresa), Is.EquivalentTo(["emisor.ruc", "emisor.ubigeo", "emisor.codigoEstablecimiento"]));
    }

    [Test]
    public void La_factura_exige_un_cliente_con_RUC_valido()
    {
        var conDni = Factura();
        conDni.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        conDni.ClienteNumeroDocumento = "12345678";
        var rucInvalido = Factura();
        rucInvalido.ClienteNumeroDocumento = "20987654321";

        Assert.Multiple(() =>
        {
            Assert.That(Campos(conDni), Is.EqualTo(["cliente.tipoDocumento"]));
            Assert.That(Campos(rucInvalido), Is.EqualTo(["cliente.numeroDocumento"]));
        });
    }

    [Test]
    public void La_boleta_valida_el_documento_segun_su_tipo()
    {
        var dniCorto = Boleta();
        dniCorto.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        dniCorto.ClienteNumeroDocumento = "1234567";
        var pasaporte = Boleta();
        pasaporte.ClienteTipoDocumento = TipoDocumentoIdentidad.Pasaporte;
        pasaporte.ClienteNumeroDocumento = "AB 123456";
        var dniCorrecto = Boleta();
        dniCorrecto.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        dniCorrecto.ClienteNumeroDocumento = "12345678";

        Assert.Multiple(() =>
        {
            Assert.That(Campos(dniCorto), Is.EqualTo(["cliente.numeroDocumento"]));
            Assert.That(Campos(pasaporte), Is.EqualTo(["cliente.numeroDocumento"]));
            Assert.That(Campos(dniCorrecto), Is.Empty);
        });
    }

    [Test]
    public void Una_boleta_grande_debe_identificar_al_cliente()
    {
        var anonima = Boleta(precio: 700.01m);
        var enElLimite = Boleta(precio: 700.00m);
        var identificada = Boleta(precio: 900.00m);
        identificada.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        identificada.ClienteNumeroDocumento = "12345678";
        identificada.ClienteNombre = "JUAN PÉREZ";

        Assert.Multiple(() =>
        {
            Assert.That(Campos(anonima), Is.EqualTo(["cliente.tipoDocumento"]));
            Assert.That(Campos(enElLimite), Is.Empty);
            Assert.That(Campos(identificada), Is.Empty);
            // El monto es un parámetro: la norma puede cambiarlo.
            Assert.That(ValidadorComprobante.Validar(anonima, EmpresaValida(), new ReglasValidacion(MontoBoletaRequiereCliente: 1000m)), Is.Empty);
        });
    }

    [Test]
    public void Valida_cada_item()
    {
        var comprobante = Factura(Linea(1, 118.00m), Linea(1, 10.00m, codigoSunat: "10100000"));
        var primero = comprobante.Items.First();
        primero.Descripcion = " ";
        primero.UnidadMedida = "unidad";

        Assert.That(Campos(comprobante), Is.EquivalentTo(["items[1].descripcion", "items[1].unidadMedida", "items[2].codigoProductoSunat"]));
    }

    [Test]
    public void Detecta_importes_que_SUNAT_rechazaria()
    {
        var igvMalCalculado = Factura();
        igvMalCalculado.Items.First().Igv = 30.00m;
        var totalAlterado = Factura();
        totalAlterado.Total = 200.00m;
        var tasaNoPermitida = Factura();
        tasaNoPermitida.PorcentajeIgv = 16m;
        var exoneradoConIgv = Factura(Linea(1, 50.00m, TipoAfectacionIgv.Exonerado));
        exoneradoConIgv.Items.First().Igv = 9.00m;

        Assert.Multiple(() =>
        {
            Assert.That(Campos(igvMalCalculado), Is.EqualTo(["items[1].igv"]));
            Assert.That(Campos(totalAlterado), Is.EqualTo(["total"]));
            Assert.That(Campos(tasaNoPermitida), Does.Contain("porcentajeIgv"));
            Assert.That(Campos(exoneradoConIgv), Is.EqualTo(["items[1].igv"]));
        });
    }

    [Test]
    public void Una_factura_sin_items_no_es_valida()
    {
        var comprobante = Factura();
        comprobante.Items.Clear();

        Assert.That(Campos(comprobante), Does.Contain("items"));
    }

    [Test]
    public void La_factura_al_credito_exige_cuotas_coherentes()
    {
        Comprobante AlCredito(params (int Numero, decimal Monto, int Dia)[] cuotas)
        {
            var comprobante = Factura(Linea(1, 300.00m));
            comprobante.FormaPago = FormaPago.Credito;
            comprobante.Cuotas = cuotas
                .Select(q => new ComprobanteCuota { Numero = q.Numero, Monto = q.Monto, FechaVencimiento = new DateOnly(2027, 2, q.Dia) })
                .ToList();
            return comprobante;
        }

        var alContadoConCuotas = AlCredito((1, 300.00m, 15));
        alContadoConCuotas.FormaPago = FormaPago.Contado;
        var vencida = AlCredito((1, 300.00m, 15));
        vencida.Cuotas.First().FechaVencimiento = new DateOnly(2027, 1, 15);

        Assert.Multiple(() =>
        {
            Assert.That(Campos(AlCredito((1, 150.00m, 15), (2, 150.00m, 28))), Is.Empty);
            Assert.That(Campos(AlCredito()), Is.EqualTo(["cuotas"]), "Sin cuotas");
            Assert.That(Campos(AlCredito((1, 200.00m, 15), (2, 200.00m, 28))), Is.EqualTo(["cuotas"]), "Supera el total");
            Assert.That(Campos(AlCredito((1, 100.00m, 15), (3, 100.00m, 28))), Is.EqualTo(["cuotas"]), "Numeración con saltos");
            Assert.That(Campos(AlCredito((1, 0m, 15))), Is.EqualTo(["cuotas"]), "Monto en cero");
            Assert.That(Campos(vencida), Is.EqualTo(["cuotas"]), "Vence el mismo día de la emisión");
            Assert.That(Campos(alContadoConCuotas), Is.EqualTo(["cuotas"]), "Al contado con cuotas");
        });
    }

    [Test]
    public void Una_nota_exige_referencia_motivo_y_sustento()
    {
        var notaDeCredito = Factura();
        notaDeCredito.TipoDocumento = TipoDocumento.NotaCredito;

        Assert.That(Campos(notaDeCredito), Is.EqualTo(["documentoModificado", "motivo.codigo", "motivo.sustento"]));
    }

    [Test]
    public void Una_nota_inafecta_con_motivo_13_es_valida_y_con_otro_tipo_no()
    {
        var valida = Factura(Linea(1, 100m, TipoAfectacionIgv.Inafecto));
        valida.TipoDocumento = TipoDocumento.NotaDebito;
        valida.Serie = "F001";
        valida.DocumentoModificadoId = 1;
        valida.DocModificadoTipo = TipoDocumento.Factura;
        valida.DocModificadoSerie = "F001";
        valida.DocModificadoNumero = 1;
        valida.MotivoCodigo = MotivoNotaDebito.Penalidades;
        valida.MotivoDescripcion = "Penalidad contractual";

        var invalida = Factura();
        invalida.TipoDocumento = TipoDocumento.NotaDebito;
        invalida.Serie = "F001";
        invalida.DocumentoModificadoId = 1;
        invalida.DocModificadoTipo = TipoDocumento.Factura;
        invalida.DocModificadoSerie = "F001";
        invalida.DocModificadoNumero = 1;
        invalida.MotivoCodigo = MotivoNotaDebito.Penalidades;
        invalida.MotivoDescripcion = "Penalidad contractual";

        Assert.Multiple(() =>
        {
            Assert.That(Campos(valida), Is.Empty);
            Assert.That(Campos(invalida), Is.EqualTo(["motivo.codigo"]));
        });
    }

    [Test]
    public async Task Valida_contra_los_catalogos_el_tipo_de_operacion_la_afectacion_y_el_codigo_de_producto()
    {
        var catalogos = new CatalogosDePrueba();
        var correcto = Factura(Linea(1, 118.00m, codigoSunat: "10101502"));
        var conProblemas = Factura(Linea(1, 118.00m, codigoSunat: "12345678"), Linea(1, 10.00m));
        conProblemas.TipoOperacion = "9999";

        var sinErrores = await ValidadorComprobante.ValidarCatalogosAsync(correcto, catalogos, catalogos);
        var errores = await ValidadorComprobante.ValidarCatalogosAsync(conProblemas, catalogos, catalogos);

        Assert.Multiple(() =>
        {
            Assert.That(sinErrores, Is.Empty);
            Assert.That(errores.Select(e => e.Campo), Is.EquivalentTo(["tipoOperacion", "items[1].codigoProductoSunat"]));
        });
    }

    /// <summary>Catálogos en memoria con los datos oficiales, en lugar de las tablas maestras.</summary>
    private sealed class CatalogosDePrueba : ICatalogosSunat, IProductosSunat
    {
        public Task<CatalogoSunat?> ObtenerAsync(string numero, CancellationToken cancellationToken = default) =>
            Task.FromResult(CatalogosSunat.Todos.FirstOrDefault(c => c.Numero == numero));

        public Task<CatalogoSunatItem?> BuscarAsync(string numero, string? codigo, CancellationToken cancellationToken = default) =>
            Task.FromResult(CatalogosSunat.Buscar(numero, codigo));

        public Task<bool> EsValidoAsync(string numero, string? codigo, DateOnly fecha, CancellationToken cancellationToken = default) =>
            Task.FromResult(CatalogosSunat.EsValido(numero, codigo, fecha));

        public void Refrescar()
        {
            // Los datos de prueba no cambian.
        }

        public Task<bool> EsValidoAsync(string? codigo, CancellationToken cancellationToken = default) =>
            Task.FromResult(CodigosProductoSunat.EsValido(codigo));

        public Task<string?> DescripcionAsync(string? codigo, CancellationToken cancellationToken = default) =>
            Task.FromResult(CodigosProductoSunat.Descripcion(codigo));

        public Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default) =>
            Task.FromResult(CodigosProductoSunat.Buscar(texto, maximo));
    }
}