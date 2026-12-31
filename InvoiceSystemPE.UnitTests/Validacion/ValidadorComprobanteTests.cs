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

    /// <summary>
    /// Almacena el estado asociado a Igv18.
    /// </summary>
    private static readonly ParametrosCalculo Igv18 = new(PorcentajeIgv: 18m, IcbperPorBolsa: 0.50m);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static Empresa EmpresaValida()
    {
        return new()
        {
            Ruc = "20123456786",
            RazonSocial = "EMPRESA DE PRUEBA S.A.C.",
            Direccion = "AV. LOS OLIVOS 123",
            Departamento = "LIMA",
            Provincia = "LIMA",
            Distrito = "MIRAFLORES",
            Ubigeo = "150122"
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cantidad">Valor de entrada 'cantidad'.</param>
    /// <param name="precio">Valor de entrada 'precio'.</param>
    /// <param name="afectacion">Valor de entrada 'afectacion'.</param>
    /// <param name="codigoSunat">Valor de entrada 'codigoSunat'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static LineaVenta Linea(decimal cantidad, decimal precio, string afectacion = TipoAfectacionIgv.Gravado, string codigoSunat = null)
    {
        return new(new ItemVenta(cantidad, precio, afectacion), "Producto de prueba", CodigoProductoSunat: codigoSunat);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="lineas">Valor de entrada 'lineas'.</param>
    /// <returns>El resultado de la operación.</returns>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="precio">Valor de entrada 'precio'.</param>
    /// <returns>El resultado de la operación.</returns>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static List<string> Campos(Comprobante comprobante, Empresa empresa = null)
    {
        return [.. ValidadorComprobante.Validar(comprobante, empresa ?? EmpresaValida()).Select(e => e.Campo)];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_factura_y_una_boleta_bien_formadas_no_tienen_errores()
    {
        var mixta = Factura(
            Linea(2, 59.00m, codigoSunat: "10101502"),
            Linea(1, 50.00m, TipoAfectacionIgv.Exonerado),
            Linea(1, 10.00m, "15"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValidadorComprobante.Validar(Factura(), EmpresaValida()), Is.Empty);
            Assert.That(ValidadorComprobante.Validar(mixta, EmpresaValida()), Is.Empty);
            Assert.That(ValidadorComprobante.Validar(Boleta(), EmpresaValida()), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Devuelve_todos_los_errores_juntos_con_mensajes_para_el_usuario()
    {
        var comprobante = Factura();
        comprobante.Serie = "B001";
        comprobante.Numero = 0;
        comprobante.Moneda = "XYZ";

        var errores = ValidadorComprobante.Validar(comprobante, EmpresaValida());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errores.Select(e => e.Campo), Is.EquivalentTo(["serie", "numero", "moneda"]));
            Assert.That(errores.First(e => e.Campo == "serie").Mensaje, Does.Contain("empieza con F"));
            Assert.That(errores.First(e => e.Campo == "serie").MessageCode, Is.EqualTo("DomainTemplates.Message008"));
            Assert.That(errores.First(e => e.Campo == "numero").MessageCode, Is.EqualTo("DomainValidation.Message029"));
            Assert.That(errores.First(e => e.Campo == "moneda").MessageCode, Is.EqualTo("DomainTemplates.Message009"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="serie">Valor de entrada 'serie'.</param>
    /// <param name="valida">Valor de entrada 'valida'.</param>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Valida_los_datos_del_emisor()
    {
        var empresa = EmpresaValida();
        empresa.Ruc = "20123456789";
        empresa.Ubigeo = "1501";
        empresa.CodigoEstablecimiento = "0";

        Assert.That(Campos(Factura(), empresa), Is.EquivalentTo(["emisor.ruc", "emisor.ubigeo", "emisor.codigoEstablecimiento"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_factura_exige_un_cliente_con_RUC_valido()
    {
        var conDni = Factura();
        conDni.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        conDni.ClienteNumeroDocumento = "12345678";
        var rucInvalido = Factura();
        rucInvalido.ClienteNumeroDocumento = "20987654321";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(conDni), Is.EqualTo(["cliente.tipoDocumento"]));
            Assert.That(Campos(rucInvalido), Is.EqualTo(["cliente.numeroDocumento"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(dniCorto), Is.EqualTo(["cliente.numeroDocumento"]));
            Assert.That(Campos(pasaporte), Is.EqualTo(["cliente.numeroDocumento"]));
            Assert.That(Campos(dniCorrecto), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_boleta_grande_debe_identificar_al_cliente()
    {
        var anonima = Boleta(precio: 700.01m);
        var enElLimite = Boleta(precio: 700.00m);
        var identificada = Boleta(precio: 900.00m);
        identificada.ClienteTipoDocumento = TipoDocumentoIdentidad.Dni;
        identificada.ClienteNumeroDocumento = "12345678";
        identificada.ClienteNombre = "JUAN PÉREZ";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(anonima), Is.EqualTo(["cliente.tipoDocumento"]));
            Assert.That(Campos(enElLimite), Is.Empty);
            Assert.That(Campos(identificada), Is.Empty);
            // El monto es un parámetro: la norma puede cambiarlo.
            Assert.That(ValidadorComprobante.Validar(anonima, EmpresaValida(), new ReglasValidacion(MontoBoletaRequiereCliente: 1000m)), Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Valida_cada_item()
    {
        var comprobante = Factura(Linea(1, 118.00m), Linea(1, 10.00m, codigoSunat: "10100000"));
        var primero = comprobante.Items.First();
        primero.Descripcion = " ";
        primero.UnidadMedida = "unidad";

        Assert.That(Campos(comprobante), Is.EquivalentTo(["items[0].descripcion", "items[0].unidadMedida", "items[1].codigoProductoSunat"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(igvMalCalculado), Is.EqualTo(["items[0].igv"]));
            Assert.That(Campos(totalAlterado), Is.EqualTo(["total"]));
            Assert.That(Campos(tasaNoPermitida), Does.Contain("porcentajeIgv"));
            Assert.That(Campos(exoneradoConIgv), Is.EqualTo(["items[0].igv"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_factura_sin_items_no_es_valida()
    {
        var comprobante = Factura();
        comprobante.Items.Clear();

        Assert.That(Campos(comprobante), Does.Contain("items"));
    }

    /// <summary>Las reglas de valor unitario identifican el caso gratuito y el caso ordinario.</summary>
    [Test]
    public void Valor_unitario_conserva_codigo_segun_la_operacion()
    {
        var ordinaria = Factura();
        ordinaria.Items.First().ValorUnitario = 0;
        var gratuita = Factura();
        gratuita.Items.First().TipoAfectacionIgv = TipoAfectacionIgv.ExoneradoGratuito;
        gratuita.Items.First().ValorUnitario = 1;

        var errorOrdinario = ValidadorComprobante.Validar(ordinaria, EmpresaValida()).First(error => error.Campo.EndsWith(".valorUnitario", StringComparison.Ordinal));
        var errorGratuito = ValidadorComprobante.Validar(gratuita, EmpresaValida()).First(error => error.Campo.EndsWith(".valorUnitario", StringComparison.Ordinal));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errorOrdinario.MessageCode, Is.EqualTo("DomainTemplates.PositiveItemValue"));
            Assert.That(errorGratuito.MessageCode, Is.EqualTo("DomainTemplates.FreeItemValue"));
        }
    }
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_factura_al_credito_exige_cuotas_coherentes()
    {
        /// <summary>
        /// Crea un comprobante de prueba al crédito con las cuotas indicadas.
        /// </summary>
        /// <param name="cuotas">Número, importe y día de vencimiento de cada cuota.</param>
        /// <returns>El comprobante configurado para pago al crédito.</returns>
        static Comprobante AlCredito(params (int Numero, decimal Monto, int Dia)[] cuotas)
        {
            var comprobante = Factura(Linea(1, 300.00m));
            comprobante.FormaPago = FormaPago.Credito;
            comprobante.Cuotas = [.. cuotas.Select(q => new ComprobanteCuota { Numero = q.Numero, Monto = q.Monto, FechaVencimiento = new DateOnly(2027, 2, q.Dia) })];

            return comprobante;
        }

        var alContadoConCuotas = AlCredito((1, 300.00m, 15));
        alContadoConCuotas.FormaPago = FormaPago.Contado;
        var conRetencion = AlCredito((1, 290.00m, 15));
        conRetencion.RetencionMonto = 20m;
        var vencida = AlCredito((1, 300.00m, 15));
        vencida.Cuotas.First().FechaVencimiento = new DateOnly(2027, 1, 15);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(AlCredito((1, 150.00m, 15), (2, 150.00m, 28))), Is.Empty);
            Assert.That(Campos(AlCredito()), Is.EqualTo(["cuotas"]), "Sin cuotas");
            Assert.That(Campos(AlCredito((1, 200.00m, 15), (2, 200.00m, 28))), Is.EqualTo(["cuotas"]), "Supera el total");
            Assert.That(ValidadorComprobante.Validar(AlCredito((1, 200.00m, 15), (2, 200.00m, 28)), EmpresaValida()).Single().MessageCode, Is.EqualTo("DomainTemplates.InstallmentsAboveTotal"));
            Assert.That(ValidadorComprobante.Validar(conRetencion, EmpresaValida()).Any(error => error.MessageCode == "DomainTemplates.InstallmentsAboveNet"), Is.True);
            Assert.That(Campos(AlCredito((1, 100.00m, 15), (3, 100.00m, 28))), Is.EqualTo(["cuotas"]), "Numeración con saltos");
            Assert.That(Campos(AlCredito((1, 0m, 15))), Is.EqualTo(["cuotas"]), "Monto en cero");
            Assert.That(Campos(vencida), Is.EqualTo(["cuotas"]), "Vence el mismo día de la emisión");
            Assert.That(Campos(alContadoConCuotas), Is.EqualTo(["cuotas"]), "Al contado con cuotas");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_nota_exige_referencia_motivo_y_sustento()
    {
        var notaDeCredito = Factura();
        notaDeCredito.TipoDocumento = TipoDocumento.NotaCredito;

        Assert.That(Campos(notaDeCredito), Is.EqualTo(["documentoModificado", "motivo.codigo", "motivo.sustento"]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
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

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(valida), Is.Empty);
            Assert.That(Campos(invalida), Is.EqualTo(["motivo.codigo"]));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Valida_contra_los_catalogos_el_tipo_de_operacion_la_afectacion_y_el_codigo_de_producto()
    {
        var catalogos = new CatalogosDePrueba();
        var correcto = Factura(Linea(1, 118.00m, codigoSunat: "10101502"));
        var conProblemas = Factura(Linea(1, 118.00m, codigoSunat: "12345678"), Linea(1, 10.00m));
        conProblemas.TipoOperacion = "9999";

        var sinErrores = await ValidadorComprobante.ValidarCatalogosAsync(correcto, catalogos, catalogos);
        var errores = await ValidadorComprobante.ValidarCatalogosAsync(conProblemas, catalogos, catalogos);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinErrores, Is.Empty);
            Assert.That(errores.Select(e => e.Campo), Is.EquivalentTo(["tipoOperacion", "items[0].codigoProductoSunat"]));
        }
    }

    /// <summary>
    /// Catálogos en memoria con los datos oficiales, en lugar de las tablas maestras.
    /// </summary>
    private sealed class CatalogosDePrueba : ICatalogosSunat, IProductosSunat
    {

        /// <summary>
        /// Obtiene la información solicitada.
        /// </summary>
        /// <param name="numero">Valor de entrada 'numero'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<CatalogoSunat> ObtenerAsync(string numero, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CatalogosSunat.Todos.FirstOrDefault(c => c.Numero == numero));
        }

        /// <summary>
        /// Busca la información que cumple los criterios indicados.
        /// </summary>
        /// <param name="numero">Valor de entrada 'numero'.</param>
        /// <param name="codigo">Valor de entrada 'codigo'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<CatalogoSunatItem> BuscarAsync(string numero, string codigo, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CatalogosSunat.Buscar(numero, codigo));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="numero">Valor de entrada 'numero'.</param>
        /// <param name="codigo">Valor de entrada 'codigo'.</param>
        /// <param name="fecha">Valor de entrada 'fecha'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<bool> EsValidoAsync(string numero, string codigo, DateOnly fecha, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CatalogosSunat.EsValido(numero, codigo, fecha));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public void Refrescar()
        {
            // Los datos de prueba no cambian.
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="codigo">Valor de entrada 'codigo'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<bool> EsValidoAsync(string codigo, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CodigosProductoSunat.EsValido(codigo));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="codigo">Valor de entrada 'codigo'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<string> DescripcionAsync(string codigo, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CodigosProductoSunat.Descripcion(codigo));
        }

        /// <summary>
        /// Busca la información que cumple los criterios indicados.
        /// </summary>
        /// <param name="texto">Texto que se utilizará en la operación.</param>
        /// <param name="maximo">Valor de entrada 'maximo'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CodigosProductoSunat.Buscar(texto, maximo));
        }
    }
}