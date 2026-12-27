using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.UnitTests.GuiasRemision;

/// <summary>
/// Reglas de forma de la GRE 2.0: datos según el tipo, el motivo y la modalidad de transporte, y series T/V.
/// </summary>
[TestFixture]
public class ReglasGuiaRemisionTests
{
    private const string RucEmpresa = "20123456789";

    private static readonly DateOnly Hoy = new(2027, 1, 15);

    /// <summary>
    /// Campos que faltan del transportista en el transporte público.
    /// </summary>
    private static readonly string[] ErroresTransportistaPublico = ["transportista.ruc", "transportista.razonSocial"];

    /// <summary>
    /// Campos que faltan en el transporte privado.
    /// </summary>
    private static readonly string[] ErroresTransportePrivado = ["vehiculoPlaca", "conductor.licencia"];

    /// <summary>
    /// Campo que falla cuando el RUC del transportista no es válido.
    /// </summary>
    private static readonly string[] ErroresRucTransportista = ["transportista.ruc"];

    /// <summary>
    /// Campos que faltan del pagador del flete.
    /// </summary>
    private static readonly string[] ErroresPagador = ["pagador.tipoDocumento", "pagador.nombre"];

    /// <summary>
    /// Campos que faltan del proveedor en una compra.
    /// </summary>
    private static readonly string[] ErroresProveedor = ["proveedor.tipoDocumento", "proveedor.nombre"];

    /// <summary>
    /// Campos que faltan del comprador en una venta con entrega a terceros.
    /// </summary>
    private static readonly string[] ErroresComprador = ["comprador.tipoDocumento", "comprador.nombre"];

    /// <summary>
    /// Campos que faltan en un traslado entre establecimientos.
    /// </summary>
    private static readonly string[] ErroresEstablecimientos = ["partida.codigoEstablecimiento", "llegada.codigoEstablecimiento"];

    /// <summary>
    /// Campo que falta cuando el motivo es "otros".
    /// </summary>
    private static readonly string[] ErroresOtrosMotivos = ["descripcionMotivo"];

    /// <summary>
    /// Campo que falla con un motivo no disponible (exportación).
    /// </summary>
    private static readonly string[] ErroresMotivoNoDisponible = ["motivoTraslado"];

    /// <summary>
    /// Errores esperados en los documentos relacionados.
    /// </summary>
    private static readonly string[] ErroresDocumentosRelacionados = ["documentos[1].numero", "documentos[2].numero", "documentos[3].rucEmisor", "documentos[4].tipoDocumento"];

    /// <summary>
    /// Errores esperados en fecha, destinatario, puntos, bienes y peso.
    /// </summary>
    private static readonly string[] ErroresDatosGenerales = ["fechaInicioTraslado", "destinatario.numeroDocumento", "destinatario.nombre", "partida.direccion", "llegada.ubigeo", "items[0].cantidad", "pesoBruto", "unidadPeso"];

    /// <summary>
    /// Campos que faltan en una guía de transportista sin remitente ni apellidos del conductor.
    /// </summary>
    private static readonly string[] ErroresRemitenteYConductor = ["remitente.tipoDocumento", "remitente.nombre", "conductor.apellidos"];

    /// <summary>Una GRE remitente con transporte público completa no tiene errores.</summary>
    [Test]
    public void Remitente_con_transporte_publico_valida()
    {
        Assert.That(ReglasGuiaRemision.Validar(Remitente("01"), Hoy, RucEmpresa), Is.Empty);
    }

    /// <summary>Los errores dinámicos conservan su código hasta el resultado de la operación.</summary>
    [Test]
    public void Validaciones_de_guia_conservan_codigos_por_campo()
    {
        var guia = Remitente("01") with { Items = [new DatosItemGuiaRemision(null, "Cajas", "BX", 0)] };
        var errores = ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa);
        var resultado = ApiResponse<object>.Invalid(errores);

        Assert.That(resultado.MessageCodes["items[0].cantidad"], Has.One.EqualTo(AppResponseCodes.Messages.GuideTemplates.Message002));
    }

    /// <summary>Con transporte público se exige el transportista; con privado, vehículo y conductor.</summary>
    [Test]
    public void Exige_los_datos_de_transporte_segun_la_modalidad()
    {
        var publico = ReglasGuiaRemision.Validar(Remitente("01") with { Transportista = new TransportistaGuiaRemision("", "", null) }, Hoy, RucEmpresa);
        var privado = ReglasGuiaRemision.Validar(Remitente("02") with { VehiculoPlaca = null, Conductor = Conductor() with { Licencia = "X" } }, Hoy, RucEmpresa);
        var privadoCompleto = ReglasGuiaRemision.Validar(Remitente("02") with { Transportista = null }, Hoy, RucEmpresa);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(publico.Keys, Is.EquivalentTo(ErroresTransportistaPublico));
            Assert.That(privado.Keys, Is.EquivalentTo(ErroresTransportePrivado));
            Assert.That(privadoCompleto, Is.Empty, "En transporte privado no se pide el transportista.");
        }
    }

    /// <summary>Con un vehículo M1 o L no se piden vehículo, conductor ni transportista.</summary>
    [Test]
    public void Vehiculo_m1_o_l_no_pide_vehiculo_ni_transportista()
    {
        var privado = Remitente("02") with { VehiculoM1L = true, VehiculoPlaca = null, Conductor = null };
        var publico = Remitente("01") with { VehiculoM1L = true, Transportista = null };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ReglasGuiaRemision.Validar(privado, Hoy, RucEmpresa), Is.Empty);
            Assert.That(ReglasGuiaRemision.Validar(publico, Hoy, RucEmpresa), Is.Empty);
        }
    }

    /// <summary>El transportista no puede ser la propia empresa: eso es transporte privado.</summary>
    [Test]
    public void El_transportista_no_es_la_propia_empresa()
    {
        var guia = Remitente("01") with { Transportista = new TransportistaGuiaRemision(RucEmpresa, "Mi empresa", null) };

        Assert.That(ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa).Keys, Is.EquivalentTo(ErroresRucTransportista));
    }

    /// <summary>La GRE transportista no lleva motivo ni modalidad, pero sí remitente, vehículo y conductor.</summary>
    [Test]
    public void Transportista_exige_remitente_vehiculo_y_conductor()
    {
        var guia = Transportista() with { Remitente = null, Conductor = Conductor() with { Apellidos = " " } };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ReglasGuiaRemision.Validar(Transportista(), Hoy, RucEmpresa), Is.Empty);
            Assert.That(ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa).Keys, Is.EquivalentTo(ErroresRemitenteYConductor));
        }
    }

    /// <summary>Si el flete lo paga un tercero, se piden sus datos.</summary>
    [Test]
    public void Transportista_pide_al_tercero_que_paga_el_flete()
    {
        var guia = Transportista() with { PagadorFlete = ReglasGuiaRemision.PagaTercero };

        Assert.That(ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa).Keys, Is.EquivalentTo(ErroresPagador));
    }

    /// <summary>Cada motivo pide sus datos: proveedor (02, 07), comprador (03), establecimientos (04) y descripción (13).</summary>
    [Test]
    public void Cada_motivo_pide_sus_datos()
    {
        var compra = ReglasGuiaRemision.Validar(Remitente("01") with { MotivoTraslado = "02", Destinatario = null }, Hoy, RucEmpresa);
        var terceros = ReglasGuiaRemision.Validar(Remitente("01") with { MotivoTraslado = "03" }, Hoy, RucEmpresa);
        var establecimientos = ReglasGuiaRemision.Validar(Remitente("02") with { MotivoTraslado = "04", Destinatario = null }, Hoy, RucEmpresa);
        var establecimientosCompletos = ReglasGuiaRemision.Validar(Remitente("02") with
        {
            MotivoTraslado = "04",
            Partida = new PuntoGuiaRemision("150101", "Av. Argentina 123, Lima", "0000"),
            Llegada = new PuntoGuiaRemision("070101", "Av. Grau 456, Callao", "0001")
        }, Hoy, RucEmpresa);
        var otros = ReglasGuiaRemision.Validar(Remitente("01") with { MotivoTraslado = "13" }, Hoy, RucEmpresa);
        var exportacion = ReglasGuiaRemision.Validar(Remitente("01") with { MotivoTraslado = "09" }, Hoy, RucEmpresa);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(compra.Keys, Is.EquivalentTo(ErroresProveedor), "En una compra el destinatario es la empresa: no se pide.");
            Assert.That(terceros.Keys, Is.EquivalentTo(ErroresComprador));
            Assert.That(establecimientos.Keys, Is.EquivalentTo(ErroresEstablecimientos));
            Assert.That(establecimientosCompletos, Is.Empty);
            Assert.That(otros.Keys, Is.EquivalentTo(ErroresOtrosMotivos));
            Assert.That(exportacion.Keys, Is.EquivalentTo(ErroresMotivoNoDisponible));
        }
    }

    /// <summary>Documentos relacionados: tipo admitido, serie y número, RUC del emisor y sin repetir.</summary>
    [Test]
    public void Valida_los_documentos_relacionados()
    {
        var guia = Remitente("01") with
        {
            Documentos =
            [
                new DocumentoRelacionadoGuia("01", "F001-123", "20100070970"),
                new DocumentoRelacionadoGuia("01", "F001-123", "20100070970"),
                new DocumentoRelacionadoGuia("03", "boleta", "20100070970"),
                new DocumentoRelacionadoGuia("09", "T001-5", null),
                new DocumentoRelacionadoGuia("50", "118-2027-10-1", null)
            ]
        };

        Assert.That(ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa).Keys, Is.EquivalentTo(ErroresDocumentosRelacionados));
    }

    /// <summary>Fecha, destinatario, puntos, bienes y peso.</summary>
    [Test]
    public void Valida_fecha_destinatario_puntos_bienes_y_peso()
    {
        var guia = Remitente("01") with
        {
            FechaInicioTraslado = new DateTime(2027, 1, 14, 0, 0, 0, DateTimeKind.Unspecified),
            Destinatario = new ParteGuiaRemision("6", "20123456788", ""),
            Llegada = new PuntoGuiaRemision("1501", "Av. Grau 456, Callao"),
            Partida = new PuntoGuiaRemision("150101", " "),
            Items = [new DatosItemGuiaRemision(null, "Cajas", "BX", 0)],
            PesoBruto = 0,
            UnidadPeso = "LBR"
        };

        Assert.That(ReglasGuiaRemision.Validar(guia, Hoy, RucEmpresa).Keys, Is.EquivalentTo(ErroresDatosGenerales));
    }

    /// <summary>Series de guía: T### para remitente y V### para transportista.</summary>
    /// <param name="tipo">Tipo de documento.</param>
    /// <param name="codigo">Serie ingresada.</param>
    /// <param name="limpio">Serie normalizada.</param>
    /// <param name="error">Mensaje esperado.</param>
    [TestCase("09", "t001", "T001", null)]
    [TestCase("31", "V002", "V002", null)]
    [TestCase("09", "V001", "V001", "La serie de una guía de remisión remitente tiene 4 caracteres y empieza con T. Ejemplo: T001.")]
    [TestCase("31", "T001", "T001", "La serie de una guía de remisión transportista tiene 4 caracteres y empieza con V. Ejemplo: V001.")]
    [TestCase("09", "T01", "T01", "La serie de una guía de remisión remitente tiene 4 caracteres y empieza con T. Ejemplo: T001.")]
    public void Valida_la_serie_de_guia(string tipo, string codigo, string limpio, string error)
    {
        Assert.That(ReglasSerie.ValidarCodigo(tipo, codigo), Is.EqualTo((limpio, error)));
    }

    /// <summary>Guía remitente completa (venta) con la modalidad indicada.</summary>
    /// <param name="modalidad">01 público o 02 privado.</param>
    /// <returns>Datos de la guía.</returns>
    private static DatosGuiaRemision Remitente(string modalidad)
    {
        return new DatosGuiaRemision
        {
            Tipo = TipoGuiaRemision.Remitente,
            Serie = "T001",
            FechaInicioTraslado = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Unspecified),
            MotivoTraslado = "01",
            ModalidadTransporte = modalidad,
            Destinatario = new ParteGuiaRemision("6", "20100070970", "Supermercados Peruanos S.A."),
            Partida = new PuntoGuiaRemision("150101", "Av. Argentina 123, Lima"),
            Llegada = new PuntoGuiaRemision("070101", "Av. Grau 456, Callao"),
            Transportista = new TransportistaGuiaRemision("20601234565", "Transportes Andinos S.A.C.", "1500123ABC"),
            VehiculoPlaca = "ABC-123",
            Conductor = Conductor(),
            Items = [new DatosItemGuiaRemision("P001", "Cajas de leche", "BX", 10)],
            ClaveIdempotencia = "clave-1",
            PesoBruto = 250.5m
        };
    }

    /// <summary>Guía transportista completa.</summary>
    /// <returns>Datos de la guía.</returns>
    private static DatosGuiaRemision Transportista()
    {
        return new DatosGuiaRemision
        {
            Tipo = TipoGuiaRemision.Transportista,
            Serie = "V001",
            FechaInicioTraslado = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Unspecified),
            Remitente = new ParteGuiaRemision("6", "20100070970", "Supermercados Peruanos S.A."),
            Destinatario = new ParteGuiaRemision("6", "20601234565", "Distribuidora Norte S.A.C."),
            PagadorFlete = ReglasGuiaRemision.PagaRemitente,
            RegistroMtc = "1500999XYZ",
            Partida = new PuntoGuiaRemision("150101", "Av. Argentina 123, Lima"),
            Llegada = new PuntoGuiaRemision("070101", "Av. Grau 456, Callao"),
            VehiculoPlaca = "XYZ987",
            Conductor = Conductor(),
            Documentos = [new DocumentoRelacionadoGuia("09", "T001-25", "20100070970")],
            Items = [new DatosItemGuiaRemision(null, "Cajas de leche", "BX", 10)],
            PesoBruto = 850m,
            UnidadPeso = "KGM"
        };
    }

    private static ConductorGuiaRemision Conductor()
    {
        return new ConductorGuiaRemision("1", "45678912", "Juan", "Pérez Quispe", "Q45678912");
    }
}