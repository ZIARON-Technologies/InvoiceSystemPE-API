namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Configuración del envío a SUNAT (sección <c>Sunat</c> de appsettings). No lleva secretos: el usuario SOL y el
/// certificado de cada empresa los entrega <c>ICredencialesSunat</c>.
/// </summary>
public sealed class OpcionesSunat
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "Sunat";

    /// <summary>
    /// Servicio de facturas, boletas y notas en el ambiente de pruebas (beta). Fuente: "Pautas servicio BETA",
    /// orientacion.sunat.gob.pe.
    /// </summary>
    public string UrlBeta { get; set; } = "https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService";

    /// <summary>Servicio de facturas, boletas y notas en producción (Manual del programador de SUNAT).</summary>
    public string UrlProduccion { get; set; } = "https://e-factura.sunat.gob.pe/ol-ti-itcpfegem/billService";

    /// <summary>Tiempo máximo de espera de una respuesta, en segundos.</summary>
    public int SegundosEspera { get; set; } = 60;

    /// <summary>
    /// Algoritmo de la firma: <c>SHA1</c> (RSA-SHA1, el de los ejemplos del Manual del programador de SUNAT) o
    /// <c>SHA256</c>. Ver <c>docs/ETAPA-2-CONTEXTO.md</c>, sección "Firma".
    /// </summary>
    public string AlgoritmoFirma { get; set; } = "SHA1";
}