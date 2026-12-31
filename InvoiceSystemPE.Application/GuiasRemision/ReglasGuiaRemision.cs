using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Validacion;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.GuiasRemision;

/// <summary>
/// Reglas de forma de la GRE 2.0 (hojas "Guía-Remitente2_0" y "Guía-Transportista2_0" de SUNAT). Los errores van por
/// campo, en camelCase, con mensajes para el usuario final. Lo que depende de la base (catálogos, ubigeos) lo revisa el
/// servicio.
/// </summary>
public static partial class ReglasGuiaRemision
{
    /// <summary>Catálogo 18: modalidad de traslado.</summary>
    public const string CatalogoModalidad = "18";

    /// <summary>Catálogo 20: motivo de traslado.</summary>
    public const string CatalogoMotivo = "20";

    /// <summary>Catálogo 61: documentos relacionados al transporte.</summary>
    public const string CatalogoDocumentoRelacionado = "61";

    /// <summary>Modalidad 01: transporte público.</summary>
    public const string TransportePublico = "01";

    /// <summary>Modalidad 02: transporte privado.</summary>
    public const string TransportePrivado = "02";

    /// <summary>Motivo 02: compra.</summary>
    public const string MotivoCompra = "02";

    /// <summary>Motivo 03: venta con entrega a terceros.</summary>
    public const string MotivoVentaEntregaTerceros = "03";

    /// <summary>Motivo 04: traslado entre establecimientos de la misma empresa.</summary>
    public const string MotivoEntreEstablecimientos = "04";

    /// <summary>Motivo 07: recojo de bienes transformados.</summary>
    public const string MotivoRecojoTransformados = "07";

    /// <summary>Motivo 13: otros.</summary>
    public const string MotivoOtros = "13";

    /// <summary>Motivo 18: traslado emisor itinerante de comprobantes de pago.</summary>
    public const string MotivoEmisorItinerante = "18";

    /// <summary>Pagador del flete: el remitente.</summary>
    public const string PagaRemitente = "Remitente";

    /// <summary>Pagador del flete: un tercero.</summary>
    public const string PagaTercero = "Tercero";

    /// <summary>Unidades del peso bruto.</summary>
    public static readonly IReadOnlyList<string> UnidadesPeso = ["KGM", "TNE"];

    /// <summary>
    /// Importación, exportación y mercancía extranjera exigen DAM, puertos y contenedores: no están disponibles en esta
    /// versión.
    /// </summary>
    public static readonly IReadOnlySet<string> MotivosNoDisponibles = new HashSet<string> { "08", "09", "19" };

    /// <summary>Motivos en los que el destinatario es la propia empresa (SUNAT ERR-2554).</summary>
    public static readonly IReadOnlySet<string> MotivosDestinatarioEsRemitente = new HashSet<string>
    {
        MotivoCompra, MotivoEntreEstablecimientos, MotivoRecojoTransformados, MotivoEmisorItinerante
    };

    /// <summary>Documentos de identidad admitidos para las partes de la guía (catálogo 06).</summary>
    public static readonly IReadOnlySet<string> DocumentosParte = new HashSet<string>
    {
        TipoDocumentoIdentidad.Ruc, TipoDocumentoIdentidad.Dni, TipoDocumentoIdentidad.CarnetExtranjeria, TipoDocumentoIdentidad.Pasaporte
    };

    /// <summary>Documentos de identidad admitidos para el conductor.</summary>
    public static readonly IReadOnlySet<string> DocumentosConductor = new HashSet<string>
    {
        TipoDocumentoIdentidad.Dni, TipoDocumentoIdentidad.CarnetExtranjeria, TipoDocumentoIdentidad.Pasaporte
    };

    /// <summary>Documentos relacionados que admite la guía remitente (catálogo 61, sin DAM ni DS).</summary>
    public static readonly IReadOnlySet<string> DocumentosRemitente = new HashSet<string>
    {
        "01", "03", "04", "09", "12", "48", "49", "71", "72", "73", "74", "75", "76", "77", "78", "80", "81"
    };

    /// <summary>Documentos relacionados que admite la guía transportista (catálogo 61, sin DAM ni DS).</summary>
    public static readonly IReadOnlySet<string> DocumentosTransportista = new HashSet<string>
    {
        "01", "03", "04", "09", "12", "31", "48", "65", "66", "67", "68", "69", "80", "82"
    };

    /// <summary>Documentos relacionados que deben indicar el RUC de quien los emitió (SUNAT ERR-3380).</summary>
    public static readonly IReadOnlySet<string> DocumentosConRuc = new HashSet<string> { "01", "03", "04", "09", "12", "31", "48" };

    /// <summary>Máximo de documentos relacionados por guía.</summary>
    public const int MaximoDocumentos = 10;

    /// <summary>La guía es remitente y el motivo exige al proveedor.</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el proveedor.</returns>
    public static bool RequiereProveedor(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Remitente && Motivo(datos) is MotivoCompra or MotivoRecojoTransformados;
    }

    /// <summary>La guía es remitente y el motivo exige al comprador.</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el comprador.</returns>
    public static bool RequiereComprador(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Remitente && Motivo(datos) == MotivoVentaEntregaTerceros;
    }

    /// <summary>El destinatario es la propia empresa (motivos 02, 04, 07 y 18).</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si el destinatario se completa con la empresa.</returns>
    public static bool DestinatarioEsLaEmpresa(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Remitente && MotivosDestinatarioEsRemitente.Contains(Motivo(datos));
    }

    /// <summary>Hay que informar el código de establecimiento de los dos puntos (motivo 04).</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si se piden los establecimientos.</returns>
    public static bool RequiereEstablecimientos(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Remitente && Motivo(datos) == MotivoEntreEstablecimientos;
    }

    /// <summary>Se informa vehículo y conductor: guía transportista, o remitente con transporte privado (salvo M1 o L).</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir vehículo y conductor.</returns>
    public static bool RequiereVehiculo(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Transportista
            || (datos.ModalidadTransporte?.Trim() == TransportePrivado && !datos.VehiculoM1L);
    }

    /// <summary>Se informa al transportista: remitente con transporte público (salvo M1 o L).</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el transportista.</returns>
    public static bool RequiereTransportista(DatosGuiaRemision datos)
    {
        return datos.Tipo == TipoGuiaRemision.Remitente && datos.ModalidadTransporte?.Trim() == TransportePublico && !datos.VehiculoM1L;
    }

    private delegate void GuideValidationErrorHandler(string campo, string mensaje, string messageCode = null);

    /// <summary>Valida la forma de los datos de la guía.</summary>
    /// <param name="datos">Datos de la guía.</param>
    /// <param name="hoyPeru">Fecha de hoy en Perú.</param>
    /// <param name="rucEmpresa">RUC de la empresa emisora.</param>
    /// <returns>Errores por campo (vacío si no hay errores).</returns>
#pragma warning disable S3776
    public static ValidationErrors Validar(DatosGuiaRemision datos, DateOnly hoyPeru, string rucEmpresa = null)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(datos);
        var errores = new ValidationErrors();
        void Error(string campo, string mensaje, string messageCode = null)
        {
            errores.AddError(campo, mensaje, messageCode);
        }
        var esRemitente = datos.Tipo == TipoGuiaRemision.Remitente;

        if (DateOnly.FromDateTime(datos.FechaInicioTraslado) < hoyPeru)
        {
            Error("fechaInicioTraslado", AppResponseMessages.GuideValidation.Message001, AppResponseCodes.Messages.GuideValidation.Message001);
        }

        if (esRemitente)
        {
            var motivo = Motivo(datos);
            if (string.IsNullOrWhiteSpace(motivo))
            {
                Error("motivoTraslado", AppResponseMessages.GuideValidation.Message002, AppResponseCodes.Messages.GuideValidation.Message002);
            }
            else if (MotivosNoDisponibles.Contains(motivo))
            {
                Error("motivoTraslado", AppResponseMessages.GuideValidation.Message003, AppResponseCodes.Messages.GuideValidation.Message003);
            }

            if (motivo == MotivoOtros)
            {
                Texto(datos.DescripcionMotivo, 100, "descripcionMotivo", AppResponseMessages.GuideValidation.MotiveDescription, AppResponseCodes.Messages.GuideValidation.MotiveDescription, Error);
            }

            if (datos.ModalidadTransporte?.Trim() is not (TransportePublico or TransportePrivado))
            {
                Error("modalidadTransporte", AppResponseMessages.GuideValidation.Message004, AppResponseCodes.Messages.GuideValidation.Message004);
            }
        }

        if (!string.IsNullOrWhiteSpace(datos.Observaciones) && (datos.Observaciones.Trim().Length > 250 || datos.Observaciones.Any(char.IsControl)))
        {
            Error("observaciones", AppResponseMessages.GuideValidation.Message005, AppResponseCodes.Messages.GuideValidation.Message005);
        }

        if (!DestinatarioEsLaEmpresa(datos))
        {
            ValidarParte(datos.Destinatario, "destinatario", AppResponseMessages.ValidationFragments.Recipient, Error);
        }

        if (RequiereProveedor(datos))
        {
            ValidarParte(datos.Proveedor, "proveedor", AppResponseMessages.ValidationFragments.Supplier, Error);
            if (datos.Proveedor?.NumeroDocumento?.Trim() is { } proveedor && proveedor == rucEmpresa)
            {
                Error("proveedor.numeroDocumento", AppResponseMessages.GuideValidation.Message006, AppResponseCodes.Messages.GuideValidation.Message006);
            }
        }

        if (RequiereComprador(datos))
        {
            ValidarParte(datos.Comprador, "comprador", AppResponseMessages.ValidationFragments.Buyer, Error);
        }

        if (!esRemitente)
        {
            ValidarParte(datos.Remitente, "remitente", AppResponseMessages.ValidationFragments.Sender, Error);
            var pagador = datos.PagadorFlete?.Trim();
            if (pagador is not (null or "" or PagaRemitente or PagaTercero))
            {
                Error("pagadorFlete", AppResponseMessages.GuideValidation.Message007, AppResponseCodes.Messages.GuideValidation.Message007);
            }

            if (pagador == PagaTercero)
            {
                ValidarParte(datos.Pagador, "pagador", AppResponseMessages.ValidationFragments.FreightPayer, Error);
            }

            OpcionalMtc(datos.RegistroMtc, "registroMtc", Error);
        }

        ValidarPunto(datos.Partida, "partida", AppResponseMessages.ValidationFragments.Departure, RequiereEstablecimientos(datos), Error);
        ValidarPunto(datos.Llegada, "llegada", AppResponseMessages.ValidationFragments.Arrival, RequiereEstablecimientos(datos), Error);

        if (RequiereTransportista(datos))
        {
            if (!Ruc.EsValido(datos.Transportista?.Ruc?.Trim()))
            {
                Error("transportista.ruc", AppResponseMessages.GuideValidation.Message008, AppResponseCodes.Messages.GuideValidation.Message008);
            }
            else if (datos.Transportista.Ruc.Trim() == rucEmpresa)
            {
                Error("transportista.ruc", AppResponseMessages.GuideValidation.Message009, AppResponseCodes.Messages.GuideValidation.Message009);
            }

            Texto(datos.Transportista?.RazonSocial, 250, "transportista.razonSocial", AppResponseMessages.GuideValidation.CarrierName, AppResponseCodes.Messages.GuideValidation.CarrierName, Error);
            OpcionalMtc(datos.Transportista?.RegistroMtc, "transportista.registroMtc", Error);
        }

        if (RequiereVehiculo(datos))
        {
            if (!Placa().IsMatch(NormalizarPlaca(datos.VehiculoPlaca)))
            {
                Error("vehiculoPlaca", AppResponseMessages.GuideValidation.Message010, AppResponseCodes.Messages.GuideValidation.Message010);
            }

            var conductor = datos.Conductor;
            if (!DocumentosConductor.Contains(conductor?.TipoDocumento?.Trim() ?? string.Empty))
            {
                Error("conductor.tipoDocumento", AppResponseMessages.GuideValidation.Message011, AppResponseCodes.Messages.GuideValidation.Message011);
            }
            else if (conductor.TipoDocumento.Trim() == TipoDocumentoIdentidad.Dni && !Dni().IsMatch(conductor.NumeroDocumento?.Trim() ?? string.Empty))
            {
                Error("conductor.numeroDocumento", AppResponseMessages.GuideValidation.Message012, AppResponseCodes.Messages.GuideValidation.Message012);
            }
            else if (!DocumentoGeneral().IsMatch(conductor.NumeroDocumento?.Trim() ?? string.Empty))
            {
                Error("conductor.numeroDocumento", AppResponseMessages.GuideValidation.Message013, AppResponseCodes.Messages.GuideValidation.Message013);
            }

            Texto(conductor?.Nombres, 250, "conductor.nombres", AppResponseMessages.GuideValidation.DriverFirstNames, AppResponseCodes.Messages.GuideValidation.DriverFirstNames, Error);
            Texto(conductor?.Apellidos, 250, "conductor.apellidos", AppResponseMessages.GuideValidation.DriverLastNames, AppResponseCodes.Messages.GuideValidation.DriverLastNames, Error);
            if (!Licencia().IsMatch((conductor?.Licencia ?? string.Empty).Trim().ToUpperInvariant()))
            {
                Error("conductor.licencia", AppResponseMessages.GuideValidation.Message014, AppResponseCodes.Messages.GuideValidation.Message014);
            }
        }

        ValidarDocumentos(datos, Error);

        if (datos.Items is null || datos.Items.Count == 0)
        {
            Error("items", AppResponseMessages.GuideValidation.Message015, AppResponseCodes.Messages.GuideValidation.Message015);
        }
        else
        {
            if (datos.Items.Count > 9999)
            {
                Error("items", AppResponseMessages.GuideValidation.Message016, AppResponseCodes.Messages.GuideValidation.Message016);
            }

            for (var i = 0; i < datos.Items.Count; i++)
            {
                var item = datos.Items[i];
                if (string.IsNullOrWhiteSpace(item?.Descripcion) || item.Descripcion.Trim().Length > 500 || item.Descripcion.Any(char.IsControl))
                {
                    Error($"items[{i}].descripcion", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message001, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message001);
                }

                if (item is null || item.Cantidad <= 0 || decimal.Round(item.Cantidad, 10) != item.Cantidad)
                {
                    Error($"items[{i}].cantidad", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message002, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message002);
                }

                if (item?.Codigo is { Length: > 30 })
                {
                    Error($"items[{i}].codigo", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message003, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message003);
                }

                if (!string.IsNullOrWhiteSpace(item?.UnidadMedida) && !Unidad().IsMatch(item.UnidadMedida.Trim().ToUpperInvariant()))
                {
                    Error($"items[{i}].unidadMedida", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message004, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message004);
                }
            }
        }

        if (datos.PesoBruto <= 0 || decimal.Round(datos.PesoBruto, 3) != datos.PesoBruto)
        {
            Error("pesoBruto", AppResponseMessages.GuideValidation.Message017, AppResponseCodes.Messages.GuideValidation.Message017);
        }

        if (!UnidadesPeso.Contains((datos.UnidadPeso ?? string.Empty).Trim().ToUpperInvariant()))
        {
            Error("unidadPeso", AppResponseMessages.GuideValidation.Message018, AppResponseCodes.Messages.GuideValidation.Message018);
        }

        return errores;
    }

    /// <summary>Placa en mayúsculas y sin guiones ni espacios.</summary>
    /// <param name="placa">Placa ingresada.</param>
    /// <returns>Placa normalizada.</returns>
    public static string NormalizarPlaca(string placa)
    {
        return (placa ?? string.Empty).Trim().ToUpperInvariant().Replace("-", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    private static string Motivo(DatosGuiaRemision datos)
    {
        return datos.MotivoTraslado?.Trim();
    }

    private static void ValidarParte(ParteGuiaRemision parte, string campo, string texto, GuideValidationErrorHandler error)
    {
        var tipo = parte?.TipoDocumento?.Trim();
        var numero = parte?.NumeroDocumento?.Trim() ?? string.Empty;
        if (!DocumentosParte.Contains(tipo ?? string.Empty))
        {
            error($"{campo}.tipoDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message005, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message005);
        }
        else if (tipo == TipoDocumentoIdentidad.Ruc && !Ruc.EsValido(numero))
        {
            error($"{campo}.numeroDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message006, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message006);
        }
        else if (tipo == TipoDocumentoIdentidad.Dni && !Dni().IsMatch(numero))
        {
            error($"{campo}.numeroDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message007, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message007);
        }
        else if (!DocumentoGeneral().IsMatch(numero))
        {
            error($"{campo}.numeroDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message008, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message008);
        }

        Texto(parte?.Nombre, 250, $"{campo}.nombre", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.PartyName, texto), AppResponseCodes.Messages.GuideTemplates.PartyName, error);
    }

    private static void ValidarPunto(PuntoGuiaRemision punto, string campo, string texto, bool pideEstablecimiento, GuideValidationErrorHandler error)
    {
        if (!Ubigeo().IsMatch(punto?.Ubigeo?.Trim() ?? string.Empty))
        {
            error($"{campo}.ubigeo", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message009, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message009);
        }

        var direccion = punto?.Direccion?.Trim() ?? string.Empty;
        if (direccion.Length is < 3 or > 500 || direccion.Any(char.IsControl))
        {
            error($"{campo}.direccion", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message010, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message010);
        }

        if (pideEstablecimiento && !Establecimiento().IsMatch(punto?.CodigoEstablecimiento?.Trim() ?? string.Empty))
        {
            error($"{campo}.codigoEstablecimiento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message011, (object)(texto)), AppResponseCodes.Messages.GuideTemplates.Message011);
        }
    }

    private static void ValidarDocumentos(DatosGuiaRemision datos, GuideValidationErrorHandler error)
    {
        var documentos = datos.Documentos ?? [];
        if (documentos.Count > MaximoDocumentos)
        {
            error("documentos", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message012, (object)(MaximoDocumentos)), AppResponseCodes.Messages.GuideTemplates.Message012);
            return;
        }

        var admitidos = datos.Tipo == TipoGuiaRemision.Remitente ? DocumentosRemitente : DocumentosTransportista;
        var vistos = new HashSet<string>();
        for (var i = 0; i < documentos.Count; i++)
        {
            var documento = documentos[i];
            var tipo = documento?.TipoDocumento?.Trim() ?? string.Empty;
            var numero = documento?.Numero?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!admitidos.Contains(tipo))
            {
                error($"documentos[{i}].tipoDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message013, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message013);
                continue;
            }

            if (DocumentosConRuc.Contains(tipo) ? !SerieNumero().IsMatch(numero) : numero.Length is < 1 or > 100)
            {
                error($"documentos[{i}].numero", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message014, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message014);
            }
            else if (!vistos.Add($"{tipo}|{numero}"))
            {
                error($"documentos[{i}].numero", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message015, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message015);
            }

            if (DocumentosConRuc.Contains(tipo) && !Ruc.EsValido(documento?.RucEmisor?.Trim()))
            {
                error($"documentos[{i}].rucEmisor", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message016, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message016);
            }
        }
    }

    private static void Texto(string valor, int maximo, string campo, string mensaje, string messageCode, GuideValidationErrorHandler error)
    {
        var limpio = valor?.Trim() ?? string.Empty;
        if (limpio.Length == 0 || limpio.Length > maximo || limpio.Any(char.IsControl))
        {
            error(campo, mensaje, messageCode);
        }
    }

    private static void OpcionalMtc(string valor, string campo, GuideValidationErrorHandler error)
    {
        if (!string.IsNullOrWhiteSpace(valor) && !Mtc().IsMatch(valor.Trim().ToUpperInvariant()))
        {
            error(campo, AppResponseMessages.GuideValidation.Message019, AppResponseCodes.Messages.GuideValidation.Message019);
        }
    }

    [GeneratedRegex("^[0-9]{8}$")]
    private static partial Regex Dni();

    [GeneratedRegex("^[A-Za-z0-9-]{1,15}$")]
    private static partial Regex DocumentoGeneral();

    [GeneratedRegex("^[0-9]{6}$")]
    private static partial Regex Ubigeo();

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex Establecimiento();

    [GeneratedRegex("^[A-Z0-9]{6,8}$")]
    private static partial Regex Placa();

    [GeneratedRegex("^[A-Z0-9]{9,10}$")]
    private static partial Regex Licencia();

    [GeneratedRegex("^[A-Z0-9]{1,20}$")]
    private static partial Regex Mtc();

    [GeneratedRegex("^[A-Z0-9]{2,3}$")]
    private static partial Regex Unidad();

    [GeneratedRegex("^[A-Z0-9]{1,4}-[0-9]{1,8}$")]
    private static partial Regex SerieNumero();
}