namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Leyendas informativas impresas en los documentos.</summary>
    public static class DocumentNotices
    {
        /// <summary>Plantilla PrintedDocument para la representación impresa.</summary>
        public const string PrintedDocument = "Representación impresa de la {0}";

        /// <summary>Plantilla Observations para la representación impresa.</summary>
        public const string Observations = "Observaciones: {0}";

        /// <summary>Plantilla Hash para la representación impresa.</summary>
        public const string Hash = "Hash: {0}";

        /// <summary>Plantilla AdvanceDeducted para la representación impresa.</summary>
        public const string AdvanceDeducted = "Anticipo deducido: {0} del {1} por {2} {3:0.00}";

        /// <summary>Plantilla ExchangeRate para la representación impresa.</summary>
        public const string ExchangeRate = "Tipo de cambio: {0}";

        /// <summary>Plantilla DetractionDetails para la representación impresa.</summary>
        public const string DetractionDetails = "Bien o servicio: {0} · {1:0.##} % · Detracción S/ {2:0.00} · Cuenta Banco de la Nación {3}";

        /// <summary>Plantilla PerceptionDetails para la representación impresa.</summary>
        public const string PerceptionDetails = "Percepción {0:0.##} %: S/ {1:0.00} · Total a cobrar con percepción: S/ {2:0.00}";

        /// <summary>Plantilla RetentionDetails para la representación impresa.</summary>
        public const string RetentionDetails = "Retención del IGV {0:0.##} %: {1} {2:0.00} (base {1} {3:0.00})";

        /// <summary>Leyenda AdvanceReceipt.</summary>
        public const string AdvanceReceipt = "Comprobante por anticipo recibido.";

        /// <summary>Leyenda ExportExempt.</summary>
        public const string ExportExempt = "Exportación: operación no gravada con el IGV.";

        /// <summary>Leyenda DetractionNotice.</summary>
        public const string DetractionNotice = "Operación sujeta al Sistema de Pago de Obligaciones Tributarias (SPOT).";

        /// <summary>Leyenda PerceptionNotice.</summary>
        public const string PerceptionNotice = "Comprobante de percepción.";

        /// <summary>Leyenda GuideQrPending.</summary>
        public const string GuideQrPending = "El QR de consulta de SUNAT aparece cuando la guía es aceptada.";

        /// <summary>Leyenda ConsultAtSunat.</summary>
        public const string ConsultAtSunat = "Consulta su validez en www.sunat.gob.pe";
    }
}