using System.Reflection;

namespace InvoiceSystemPE.Common;

/// <summary>Códigos estables utilizados en las respuestas de la API.</summary>
public static class AppResponseCodes
{
    /// <summary>Operación prohibida.</summary>
    public const string Forbidden = "403";

    /// <summary>Conflicto con el estado actual.</summary>
    public const string Conflict = "409";

    /// <summary>La solicitud supera el tamaño permitido.</summary>
    public const string PayloadTooLarge = "413";

    /// <summary>Se excedió el límite de solicitudes.</summary>
    public const string TooManyRequests = "429";

    /// <summary>Error inesperado del servidor.</summary>
    public const string InternalError = "500";

    /// <summary>El servicio no está disponible.</summary>
    public const string ServiceUnavailable = "503";

    /// <summary>La sesión fue reemplazada por otro inicio de sesión.</summary>
    public const string SessionReplacedError = "sesion-reemplazada";

    /// <summary>El desafío de autenticación venció.</summary>
    public const string ChallengeExpired = "desafio-vencido";

    /// <summary>El correo de la cuenta aún no está confirmado.</summary>
    public const string EmailUnconfirmedError = "correo-sin-confirmar";

    /// <summary>La empresa seleccionada cambió en otra pestaña.</summary>
    public const string CompanyChangedError = "empresa-cambiada";

    /// <summary>La operación requiere reautenticación.</summary>
    public const string ReauthenticationRequired = "reautenticacion-requerida";

    /// <summary>La solicitud no procede de un origen autorizado.</summary>
    public const string OriginNotAllowed = "origen-no-permitido";
    /// <summary>Índice de los textos fijos del catálogo por su código estable.</summary>
    private static readonly Dictionary<string, string> MessageCodes = BuildMessageCodes();

    /// <summary>Obtiene el código del mensaje fijo; devuelve null cuando el texto no está catalogado.</summary>
    public static string FindMessageCode(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return null;
        }

        return MessageCodes.TryGetValue(message, out var code) ? code : null;
    }

    /// <summary>Construye el índice sin modificar los mensajes ni los códigos HTTP existentes.</summary>
    private static Dictionary<string, string> BuildMessageCodes()
    {
        var codes = new Dictionary<string, string>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var category in typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public).OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            foreach (var field in category.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                if (field.IsLiteral && field.FieldType == typeof(string) && field.GetRawConstantValue() is string message
                    && !ambiguous.Contains(message) && !codes.TryAdd(message, $"{category.Name}.{field.Name}"))
                {
                    codes.Remove(message);
                    ambiguous.Add(message);
                }
            }
        }

        return codes;
    }

    /// <summary>Identificadores estables de los mensajes centralizados.</summary>
    public static class Messages
    {
        /// <summary>Identificadores de leyendas de documentos.</summary>
        public static class DocumentNotices
        {
            /// <summary>Identificador de PrintedDocument.</summary>
            public const string PrintedDocument = "DocumentNotices.PrintedDocument";

            /// <summary>Identificador de Observations.</summary>
            public const string Observations = "DocumentNotices.Observations";

            /// <summary>Identificador de Hash.</summary>
            public const string Hash = "DocumentNotices.Hash";

            /// <summary>Identificador de AdvanceDeducted.</summary>
            public const string AdvanceDeducted = "DocumentNotices.AdvanceDeducted";

            /// <summary>Identificador de ExchangeRate.</summary>
            public const string ExchangeRate = "DocumentNotices.ExchangeRate";

            /// <summary>Identificador de DetractionDetails.</summary>
            public const string DetractionDetails = "DocumentNotices.DetractionDetails";

            /// <summary>Identificador de PerceptionDetails.</summary>
            public const string PerceptionDetails = "DocumentNotices.PerceptionDetails";

            /// <summary>Identificador de RetentionDetails.</summary>
            public const string RetentionDetails = "DocumentNotices.RetentionDetails";

            /// <summary>Identificador de AdvanceReceipt.</summary>
            public const string AdvanceReceipt = "DocumentNotices.AdvanceReceipt";

            /// <summary>Identificador de ExportExempt.</summary>
            public const string ExportExempt = "DocumentNotices.ExportExempt";

            /// <summary>Identificador de DetractionNotice.</summary>
            public const string DetractionNotice = "DocumentNotices.DetractionNotice";

            /// <summary>Identificador de PerceptionNotice.</summary>
            public const string PerceptionNotice = "DocumentNotices.PerceptionNotice";

            /// <summary>Identificador de GuideQrPending.</summary>
            public const string GuideQrPending = "DocumentNotices.GuideQrPending";

        }

        /// <summary>Identificadores de etiquetas de documentos.</summary>
        public static class DocumentLabels
        {
            /// <summary>Identificador de Description.</summary>
            public const string Description = "DocumentLabels.Description";

            /// <summary>Identificador de QuantityShort.</summary>
            public const string QuantityShort = "DocumentLabels.QuantityShort";

            /// <summary>Identificador de Total.</summary>
            public const string Total = "DocumentLabels.Total";

            /// <summary>Identificador de Invoice.</summary>
            public const string Invoice = "DocumentLabels.Invoice";

            /// <summary>Identificador de Receipt.</summary>
            public const string Receipt = "DocumentLabels.Receipt";

            /// <summary>Identificador de CreditNote.</summary>
            public const string CreditNote = "DocumentLabels.CreditNote";

            /// <summary>Identificador de DebitNote.</summary>
            public const string DebitNote = "DocumentLabels.DebitNote";

            /// <summary>Identificador de ElectronicDocument.</summary>
            public const string ElectronicDocument = "DocumentLabels.ElectronicDocument";

            /// <summary>Identificador de TransferDetails.</summary>
            public const string TransferDetails = "DocumentLabels.TransferDetails";

            /// <summary>Identificador de IssueDate.</summary>
            public const string IssueDate = "DocumentLabels.IssueDate";

            /// <summary>Identificador de CarrierDelivery.</summary>
            public const string CarrierDelivery = "DocumentLabels.CarrierDelivery";

            /// <summary>Identificador de TransferStart.</summary>
            public const string TransferStart = "DocumentLabels.TransferStart";

            /// <summary>Identificador de Reason.</summary>
            public const string Reason = "DocumentLabels.Reason";

            /// <summary>Identificador de TransportMode.</summary>
            public const string TransportMode = "DocumentLabels.TransportMode";

            /// <summary>Identificador del sufijo para vehículos M1 o L.</summary>
            public const string SmallVehicleSuffix = "DocumentLabels.SmallVehicleSuffix";

            /// <summary>Identificador de PublicTransport.</summary>
            public const string PublicTransport = "DocumentLabels.PublicTransport";

            /// <summary>Identificador de PrivateTransport.</summary>
            public const string PrivateTransport = "DocumentLabels.PrivateTransport";

            /// <summary>Identificador de FreightPayer.</summary>
            public const string FreightPayer = "DocumentLabels.FreightPayer";

            /// <summary>Identificador de GrossWeight.</summary>
            public const string GrossWeight = "DocumentLabels.GrossWeight";

            /// <summary>Identificador de Parties.</summary>
            public const string Parties = "DocumentLabels.Parties";

            /// <summary>Identificador de Sender.</summary>
            public const string Sender = "DocumentLabels.Sender";

            /// <summary>Identificador de Recipient.</summary>
            public const string Recipient = "DocumentLabels.Recipient";

            /// <summary>Identificador de Supplier.</summary>
            public const string Supplier = "DocumentLabels.Supplier";

            /// <summary>Identificador de Buyer.</summary>
            public const string Buyer = "DocumentLabels.Buyer";

            /// <summary>Identificador de Route.</summary>
            public const string Route = "DocumentLabels.Route";

            /// <summary>Identificador de Origin.</summary>
            public const string Origin = "DocumentLabels.Origin";

            /// <summary>Identificador de Destination.</summary>
            public const string Destination = "DocumentLabels.Destination";

            /// <summary>Identificador de Transport.</summary>
            public const string Transport = "DocumentLabels.Transport";

            /// <summary>Identificador de Carrier.</summary>
            public const string Carrier = "DocumentLabels.Carrier";

            /// <summary>Identificador de MtcRegistration.</summary>
            public const string MtcRegistration = "DocumentLabels.MtcRegistration";

            /// <summary>Identificador de Vehicle.</summary>
            public const string Vehicle = "DocumentLabels.Vehicle";

            /// <summary>Identificador de Driver.</summary>
            public const string Driver = "DocumentLabels.Driver";

            /// <summary>Identificador de RelatedDocuments.</summary>
            public const string RelatedDocuments = "DocumentLabels.RelatedDocuments";

            /// <summary>Identificador de ItemNumber.</summary>
            public const string ItemNumber = "DocumentLabels.ItemNumber";

            /// <summary>Identificador de Code.</summary>
            public const string Code = "DocumentLabels.Code";

            /// <summary>Identificador de Goods.</summary>
            public const string Goods = "DocumentLabels.Goods";

            /// <summary>Identificador de Quantity.</summary>
            public const string Quantity = "DocumentLabels.Quantity";

            /// <summary>Identificador de UnitShort.</summary>
            public const string UnitShort = "DocumentLabels.UnitShort";

            /// <summary>Identificador de GuideRepresentation.</summary>
            public const string GuideRepresentation = "DocumentLabels.GuideRepresentation";

            /// <summary>Identificador de SenderGuide.</summary>
            public const string SenderGuide = "DocumentLabels.SenderGuide";

            /// <summary>Identificador de CarrierGuide.</summary>
            public const string CarrierGuide = "DocumentLabels.CarrierGuide";

            /// <summary>Identificador de Pending.</summary>
            public const string Pending = "DocumentLabels.Pending";

        }

        /// <summary>Identificadores de textos de correo.</summary>
        public static class EmailBody
        {
            /// <summary>Identificador de VoucherSubject.</summary>
            public const string VoucherSubject = "EmailBody.VoucherSubject";

            /// <summary>Identificador de BrowserFallback.</summary>
            public const string BrowserFallback = "EmailBody.BrowserFallback";

            /// <summary>Identificador de BrowserWithSystem.</summary>
            public const string BrowserWithSystem = "EmailBody.BrowserWithSystem";

            /// <summary>Identificador de AlertGreeting.</summary>
            public const string AlertGreeting = "EmailBody.AlertGreeting";

            /// <summary>Identificador de SecurityGreeting.</summary>
            public const string SecurityGreeting = "EmailBody.SecurityGreeting";

            /// <summary>Identificador de IssueDateLabel.</summary>
            public const string IssueDateLabel = "EmailBody.IssueDateLabel";

            /// <summary>Identificador de DateLabel.</summary>
            public const string DateLabel = "EmailBody.DateLabel";

            /// <summary>Identificador de OriginLabel.</summary>
            public const string OriginLabel = "EmailBody.OriginLabel";

            /// <summary>Identificador de PeruTime.</summary>
            public const string PeruTime = "EmailBody.PeruTime";

            /// <summary>Identificador de IssuerLabel.</summary>
            public const string IssuerLabel = "EmailBody.IssuerLabel";

            /// <summary>Identificador de VoucherLabel.</summary>
            public const string VoucherLabel = "EmailBody.VoucherLabel";

            /// <summary>Identificador de TotalLabel.</summary>
            public const string TotalLabel = "EmailBody.TotalLabel";

            /// <summary>Identificador de SecurityAdviceHtml.</summary>
            public const string SecurityAdviceHtml = "EmailBody.SecurityAdviceHtml";

            /// <summary>Identificador de SecurityAdviceText.</summary>
            public const string SecurityAdviceText = "EmailBody.SecurityAdviceText";

            /// <summary>Identificador de SecurityButton.</summary>
            public const string SecurityButton = "EmailBody.SecurityButton";

            /// <summary>Identificador de VoucherIntro.</summary>
            public const string VoucherIntro = "EmailBody.VoucherIntro";

            /// <summary>Identificador de VoucherAdvice.</summary>
            public const string VoucherAdvice = "EmailBody.VoucherAdvice";

            /// <summary>Identificador de AutomatedNotice.</summary>
            public const string AutomatedNotice = "EmailBody.AutomatedNotice";

            /// <summary>Identificador de ProductNotice.</summary>
            public const string ProductNotice = "EmailBody.ProductNotice";

            /// <summary>Identificador de BrandTagline.</summary>
            public const string BrandTagline = "EmailBody.BrandTagline";

            /// <summary>Identificador de ConfirmationIntro.</summary>
            public const string ConfirmationIntro = "EmailBody.ConfirmationIntro";

            /// <summary>Identificador de ConfirmationButton.</summary>
            public const string ConfirmationButton = "EmailBody.ConfirmationButton";

            /// <summary>Identificador de LinkExpiryHtml.</summary>
            public const string LinkExpiryHtml = "EmailBody.LinkExpiryHtml";

            /// <summary>Identificador de ConfirmationLinkText.</summary>
            public const string ConfirmationLinkText = "EmailBody.ConfirmationLinkText";

            /// <summary>Identificador de ConfirmationSafety.</summary>
            public const string ConfirmationSafety = "EmailBody.ConfirmationSafety";

            /// <summary>Identificador de RecoveryIntroHtml.</summary>
            public const string RecoveryIntroHtml = "EmailBody.RecoveryIntroHtml";

            /// <summary>Identificador de RecoveryIntroText.</summary>
            public const string RecoveryIntroText = "EmailBody.RecoveryIntroText";

            /// <summary>Identificador de RecoveryButton.</summary>
            public const string RecoveryButton = "EmailBody.RecoveryButton";

            /// <summary>Identificador de RecoveryLinkText.</summary>
            public const string RecoveryLinkText = "EmailBody.RecoveryLinkText";

            /// <summary>Identificador de RecoverySafety.</summary>
            public const string RecoverySafety = "EmailBody.RecoverySafety";

            /// <summary>Identificador de VerificationIntro.</summary>
            public const string VerificationIntro = "EmailBody.VerificationIntro";

            /// <summary>Identificador de VerificationExpiry.</summary>
            public const string VerificationExpiry = "EmailBody.VerificationExpiry";

            /// <summary>Identificador de VerificationSafety.</summary>
            public const string VerificationSafety = "EmailBody.VerificationSafety";

        }

        /// <summary>Identificadores de los textos de documentación de la API.</summary>
        public static class ApiDocumentation
        {
            /// <summary>Identificador del nombre de API interna.</summary>
            public const string InternalMenu = "ApiDocumentation.InternalMenu";

            /// <summary>Identificador del nombre de API pública.</summary>
            public const string PublicMenu = "ApiDocumentation.PublicMenu";

            /// <summary>Identificador de InternalTitle.</summary>
            public const string InternalTitle = "ApiDocumentation.InternalTitle";

            /// <summary>Identificador de InternalDescription.</summary>
            public const string InternalDescription = "ApiDocumentation.InternalDescription";

            /// <summary>Identificador de PublicTitle.</summary>
            public const string PublicTitle = "ApiDocumentation.PublicTitle";

            /// <summary>Identificador de PublicDescription.</summary>
            public const string PublicDescription = "ApiDocumentation.PublicDescription";

            /// <summary>Identificador de BearerDescription.</summary>
            public const string BearerDescription = "ApiDocumentation.BearerDescription";

            /// <summary>Identificador de ApiKeyDescription.</summary>
            public const string ApiKeyDescription = "ApiDocumentation.ApiKeyDescription";

        }

        /// <summary>Descripciones técnicas sin datos sensibles.</summary>
        public static class ProtectedDescriptions
        {
            /// <summary>Descripción ThreeDsData.</summary>
            public const string ThreeDsData = "ProtectedDescriptions.ThreeDsData";

            /// <summary>Descripción TokenizedRequest.</summary>
            public const string TokenizedRequest = "ProtectedDescriptions.TokenizedRequest";

            /// <summary>Descripción AuthenticationRequest.</summary>
            public const string AuthenticationRequest = "ProtectedDescriptions.AuthenticationRequest";

            /// <summary>Descripción PaymentRequest.</summary>
            public const string PaymentRequest = "ProtectedDescriptions.PaymentRequest";

        }

        /// <summary>Fragmentos compartidos de validación y respuestas técnicas.</summary>
        public static class ValidationFragments
        {
            /// <summary>Fragmento YourNames.</summary>
            public const string YourNames = "ValidationFragments.YourNames";

            /// <summary>Fragmento YourPossessive.</summary>
            public const string YourPossessive = "ValidationFragments.YourPossessive";

            /// <summary>Fragmento TheirPossessive.</summary>
            public const string TheirPossessive = "ValidationFragments.TheirPossessive";


            /// <summary>Plantilla PaternalSurname.</summary>
            public const string PaternalSurname = "ValidationFragments.PaternalSurname";

            /// <summary>Plantilla MaternalSurname.</summary>
            public const string MaternalSurname = "ValidationFragments.MaternalSurname";


            /// <summary>Fragmento TaxRate.</summary>
            public const string TaxRate = "ValidationFragments.TaxRate";

            /// <summary>Fragmento GlobalDiscount.</summary>
            public const string GlobalDiscount = "ValidationFragments.GlobalDiscount";

            /// <summary>Fragmento ItemDiscount.</summary>
            public const string ItemDiscount = "ValidationFragments.ItemDiscount";

            /// <summary>Fragmento Recipient.</summary>
            public const string Recipient = "ValidationFragments.Recipient";

            /// <summary>Fragmento Supplier.</summary>
            public const string Supplier = "ValidationFragments.Supplier";

            /// <summary>Fragmento Buyer.</summary>
            public const string Buyer = "ValidationFragments.Buyer";

            /// <summary>Fragmento Sender.</summary>
            public const string Sender = "ValidationFragments.Sender";

            /// <summary>Fragmento FreightPayer.</summary>
            public const string FreightPayer = "ValidationFragments.FreightPayer";

            /// <summary>Fragmento Departure.</summary>
            public const string Departure = "ValidationFragments.Departure";

            /// <summary>Fragmento Arrival.</summary>
            public const string Arrival = "ValidationFragments.Arrival";

            /// <summary>Fragmento TaxedOperations.</summary>
            public const string TaxedOperations = "ValidationFragments.TaxedOperations";

            /// <summary>Fragmento ExemptOperations.</summary>
            public const string ExemptOperations = "ValidationFragments.ExemptOperations";

            /// <summary>Fragmento UnaffectedOperations.</summary>
            public const string UnaffectedOperations = "ValidationFragments.UnaffectedOperations";

            /// <summary>Fragmento FreeOperations.</summary>
            public const string FreeOperations = "ValidationFragments.FreeOperations";

            /// <summary>Fragmento ExportOperations.</summary>
            public const string ExportOperations = "ValidationFragments.ExportOperations";

            /// <summary>Fragmento Total.</summary>
            public const string Total = "ValidationFragments.Total";

            /// <summary>Fragmento Igv.</summary>
            public const string Igv = "ValidationFragments.Igv";

            /// <summary>Fragmento Icbper.</summary>
            public const string Icbper = "ValidationFragments.Icbper";

            /// <summary>Fragmento ThreeDsRequired.</summary>
            public const string ThreeDsRequired = "ValidationFragments.ThreeDsRequired";

        }

        /// <summary>Mensajes de DomainFailures.</summary>
        public static class DomainFailures
        {
            /// <summary>Mensaje InvalidPromotion.</summary>
            public const string InvalidPromotion = "DomainFailures.InvalidPromotion";

            /// <summary>Mensaje AmountOutOfRange.</summary>
            public const string AmountOutOfRange = "DomainFailures.AmountOutOfRange";

        }

        /// <summary>Mensajes de DomainFragments.</summary>
        public static class DomainFragments
        {
            /// <summary>Mensaje ReceiptSeries.</summary>
            public const string ReceiptSeries = "DomainFragments.ReceiptSeries";

            /// <summary>Mensaje NoteSeries.</summary>
            public const string NoteSeries = "DomainFragments.NoteSeries";

            /// <summary>Mensaje InvoiceSeries.</summary>
            public const string InvoiceSeries = "DomainFragments.InvoiceSeries";

        }

        /// <summary>Códigos de mensajes de validación con valores variables.</summary>
        public static class ValidationDetails
        {
            /// <summary>Código de un error de cálculo del comprobante.</summary>
            public const string CalculationFailure = "ValidationDetails.CalculationFailure";

            /// <summary>Código de ChooseOrigin.</summary>
            public const string ChooseOrigin = "ValidationDetails.ChooseOrigin";

            /// <summary>Código de ChooseType.</summary>
            public const string ChooseType = "ValidationDetails.ChooseType";

            /// <summary>Código de ChooseResult.</summary>
            public const string ChooseResult = "ValidationDetails.ChooseResult";

            /// <summary>Código de EmissionDateLimit.</summary>
            public const string EmissionDateLimit = "ValidationDetails.EmissionDateLimit";

            /// <summary>Código de GuideSeriesPrefix.</summary>
            public const string GuideSeriesPrefix = "ValidationDetails.GuideSeriesPrefix";

            /// <summary>Código de SupportTicket.</summary>
            public const string SupportTicket = "ValidationDetails.SupportTicket";

        }

        /// <summary>Mensajes de las operaciones HTTP.</summary>
        public static class EndpointOperations
        {
            /// <summary>Identificador del reporte de telemetría recibido.</summary>
            public const string TelemetryReceived = "EndpointOperations.TelemetryReceived";

            /// <summary>Mensaje PlataformaPanelConsultarEliminacionTarjeta.</summary>
            public const string PlataformaPanelConsultarEliminacionTarjeta = "EndpointOperations.PlataformaPanelConsultarEliminacionTarjeta";

            /// <summary>Mensaje PlataformaPanelConciliarTarjeta.</summary>
            public const string PlataformaPanelConciliarTarjeta = "EndpointOperations.PlataformaPanelConciliarTarjeta";

            /// <summary>Mensaje PlataformaPanelListarTarjetasPendientes.</summary>
            public const string PlataformaPanelListarTarjetasPendientes = "EndpointOperations.PlataformaPanelListarTarjetasPendientes";

            /// <summary>Mensaje PlataformaPanelConciliar.</summary>
            public const string PlataformaPanelConciliar = "EndpointOperations.PlataformaPanelConciliar";

            /// <summary>Mensaje PlataformaPanelCerrarIntento.</summary>
            public const string PlataformaPanelCerrarIntento = "EndpointOperations.PlataformaPanelCerrarIntento";

            /// <summary>Mensaje PlataformaPanelListarIntentosPendientes.</summary>
            public const string PlataformaPanelListarIntentosPendientes = "EndpointOperations.PlataformaPanelListarIntentosPendientes";

            /// <summary>Mensaje PlataformaPanelRevisarIncidencia.</summary>
            public const string PlataformaPanelRevisarIncidencia = "EndpointOperations.PlataformaPanelRevisarIncidencia";

            /// <summary>Mensaje PlataformaPanelListarIncidencias.</summary>
            public const string PlataformaPanelListarIncidencias = "EndpointOperations.PlataformaPanelListarIncidencias";

            /// <summary>Mensaje PlataformaPanelObtener.</summary>
            public const string PlataformaPanelObtener = "EndpointOperations.PlataformaPanelObtener";

            /// <summary>Mensaje PlataformaPanelListarPagosCuenta.</summary>
            public const string PlataformaPanelListarPagosCuenta = "EndpointOperations.PlataformaPanelListarPagosCuenta";

            /// <summary>Mensaje PlataformaPanelListarPeriodosCuenta.</summary>
            public const string PlataformaPanelListarPeriodosCuenta = "EndpointOperations.PlataformaPanelListarPeriodosCuenta";

            /// <summary>Mensaje PlataformaPanelListarCuentas.</summary>
            public const string PlataformaPanelListarCuentas = "EndpointOperations.PlataformaPanelListarCuentas";

            /// <summary>Mensaje ComprobantesCompartidosObtener.</summary>
            public const string ComprobantesCompartidosObtener = "EndpointOperations.ComprobantesCompartidosObtener";

            /// <summary>Mensaje HealthGet.</summary>
            public const string HealthGet = "EndpointOperations.HealthGet";


            /// <summary>Mensaje SeguridadListarPermisos.</summary>
            public const string SeguridadListarPermisos = "EndpointOperations.SeguridadListarPermisos";

            /// <summary>Mensaje SeguridadListarPerfiles.</summary>
            public const string SeguridadListarPerfiles = "EndpointOperations.SeguridadListarPerfiles";

            /// <summary>Mensaje SeguridadCrearPerfil.</summary>
            public const string SeguridadCrearPerfil = "EndpointOperations.SeguridadCrearPerfil";

            /// <summary>Mensaje SeguridadActualizarPerfil.</summary>
            public const string SeguridadActualizarPerfil = "EndpointOperations.SeguridadActualizarPerfil";

            /// <summary>Mensaje SeguridadEliminarPerfil.</summary>
            public const string SeguridadEliminarPerfil = "EndpointOperations.SeguridadEliminarPerfil";

            /// <summary>Mensaje SeguridadListarUsuarios.</summary>
            public const string SeguridadListarUsuarios = "EndpointOperations.SeguridadListarUsuarios";

            /// <summary>Mensaje SeguridadAgregarUsuario.</summary>
            public const string SeguridadAgregarUsuario = "EndpointOperations.SeguridadAgregarUsuario";

            /// <summary>Mensaje SeguridadActualizarAcceso.</summary>
            public const string SeguridadActualizarAcceso = "EndpointOperations.SeguridadActualizarAcceso";

            /// <summary>Mensaje SeguridadQuitarAcceso.</summary>
            public const string SeguridadQuitarAcceso = "EndpointOperations.SeguridadQuitarAcceso";

            /// <summary>Mensaje SeguridadRestablecerAcceso.</summary>
            public const string SeguridadRestablecerAcceso = "EndpointOperations.SeguridadRestablecerAcceso";

            /// <summary>Mensaje SeguridadCuentaEstado.</summary>
            public const string SeguridadCuentaEstado = "EndpointOperations.SeguridadCuentaEstado";

            /// <summary>Mensaje SeguridadCuentaIniciarMfa.</summary>
            public const string SeguridadCuentaIniciarMfa = "EndpointOperations.SeguridadCuentaIniciarMfa";

            /// <summary>Mensaje SeguridadCuentaConfirmarMfa.</summary>
            public const string SeguridadCuentaConfirmarMfa = "EndpointOperations.SeguridadCuentaConfirmarMfa";

            /// <summary>Mensaje SeguridadCuentaRegenerarCodigos.</summary>
            public const string SeguridadCuentaRegenerarCodigos = "EndpointOperations.SeguridadCuentaRegenerarCodigos";

            /// <summary>Mensaje SeguridadCuentaDesactivarMfa.</summary>
            public const string SeguridadCuentaDesactivarMfa = "EndpointOperations.SeguridadCuentaDesactivarMfa";

            /// <summary>Mensaje SeguridadCuentaEnviarCodigoTelefono.</summary>
            public const string SeguridadCuentaEnviarCodigoTelefono = "EndpointOperations.SeguridadCuentaEnviarCodigoTelefono";

            /// <summary>Mensaje SeguridadCuentaVerificarTelefono.</summary>
            public const string SeguridadCuentaVerificarTelefono = "EndpointOperations.SeguridadCuentaVerificarTelefono";

            /// <summary>Mensaje SeguridadCuentaActividad.</summary>
            public const string SeguridadCuentaActividad = "EndpointOperations.SeguridadCuentaActividad";

            /// <summary>Mensaje SeguridadCuentaReautenticar.</summary>
            public const string SeguridadCuentaReautenticar = "EndpointOperations.SeguridadCuentaReautenticar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoRegistrar.</summary>
            public const string SolicitudesPlanPersonalizadoRegistrar = "EndpointOperations.SolicitudesPlanPersonalizadoRegistrar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoRetirar.</summary>
            public const string SolicitudesPlanPersonalizadoRetirar = "EndpointOperations.SolicitudesPlanPersonalizadoRetirar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoObtenerPropuesta.</summary>
            public const string SolicitudesPlanPersonalizadoObtenerPropuesta = "EndpointOperations.SolicitudesPlanPersonalizadoObtenerPropuesta";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoHistorial.</summary>
            public const string SolicitudesPlanPersonalizadoHistorial = "EndpointOperations.SolicitudesPlanPersonalizadoHistorial";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCotizarInmediata.</summary>
            public const string SolicitudesPlanPersonalizadoCotizarInmediata = "EndpointOperations.SolicitudesPlanPersonalizadoCotizarInmediata";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoAceptar.</summary>
            public const string SolicitudesPlanPersonalizadoAceptar = "EndpointOperations.SolicitudesPlanPersonalizadoAceptar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrden.</summary>
            public const string SolicitudesPlanPersonalizadoCrearOrden = "EndpointOperations.SolicitudesPlanPersonalizadoCrearOrden";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrdenInmediata.</summary>
            public const string SolicitudesPlanPersonalizadoCrearOrdenInmediata = "EndpointOperations.SolicitudesPlanPersonalizadoCrearOrdenInmediata";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoAplicarGratuita.</summary>
            public const string SolicitudesPlanPersonalizadoAplicarGratuita = "EndpointOperations.SolicitudesPlanPersonalizadoAplicarGratuita";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoListar.</summary>
            public const string SolicitudesPlanPersonalizadoListar = "EndpointOperations.SolicitudesPlanPersonalizadoListar";

            /// <summary>Mensaje SuscripcionConsultarMediosPago.</summary>
            public const string SuscripcionConsultarMediosPago = "EndpointOperations.SuscripcionConsultarMediosPago";

            /// <summary>Mensaje SuscripcionConsultarTransferencia.</summary>
            public const string SuscripcionConsultarTransferencia = "EndpointOperations.SuscripcionConsultarTransferencia";

            /// <summary>Mensaje SuscripcionListarPlanes.</summary>
            public const string SuscripcionListarPlanes = "EndpointOperations.SuscripcionListarPlanes";

            /// <summary>Mensaje SuscripcionObtener.</summary>
            public const string SuscripcionObtener = "EndpointOperations.SuscripcionObtener";

            /// <summary>Mensaje SuscripcionCotizar.</summary>
            public const string SuscripcionCotizar = "EndpointOperations.SuscripcionCotizar";

            /// <summary>Mensaje SuscripcionCotizarCupon.</summary>
            public const string SuscripcionCotizarCupon = "EndpointOperations.SuscripcionCotizarCupon";

            /// <summary>Mensaje SuscripcionCotizarCambio.</summary>
            public const string SuscripcionCotizarCambio = "EndpointOperations.SuscripcionCotizarCambio";

            /// <summary>Mensaje SuscripcionCrearOrden.</summary>
            public const string SuscripcionCrearOrden = "EndpointOperations.SuscripcionCrearOrden";

            /// <summary>Mensaje SuscripcionCrearOrdenConCupon.</summary>
            public const string SuscripcionCrearOrdenConCupon = "EndpointOperations.SuscripcionCrearOrdenConCupon";

            /// <summary>Mensaje SuscripcionAplicarCuponSinCobro.</summary>
            public const string SuscripcionAplicarCuponSinCobro = "EndpointOperations.SuscripcionAplicarCuponSinCobro";

            /// <summary>Mensaje SuscripcionLiberarCupon.</summary>
            public const string SuscripcionLiberarCupon = "EndpointOperations.SuscripcionLiberarCupon";

            /// <summary>Mensaje SuscripcionCrearOrdenCambio.</summary>
            public const string SuscripcionCrearOrdenCambio = "EndpointOperations.SuscripcionCrearOrdenCambio";

            /// <summary>Mensaje SuscripcionAceptarOrdenCambio.</summary>
            public const string SuscripcionAceptarOrdenCambio = "EndpointOperations.SuscripcionAceptarOrdenCambio";

            /// <summary>Mensaje SuscripcionAplicarCambioSinCobro.</summary>
            public const string SuscripcionAplicarCambioSinCobro = "EndpointOperations.SuscripcionAplicarCambioSinCobro";

            /// <summary>Mensaje SuscripcionListarOrdenes.</summary>
            public const string SuscripcionListarOrdenes = "EndpointOperations.SuscripcionListarOrdenes";

            /// <summary>Mensaje SuscripcionPrepararCheckout.</summary>
            public const string SuscripcionPrepararCheckout = "EndpointOperations.SuscripcionPrepararCheckout";

            /// <summary>Mensaje SuscripcionObtenerCheckout.</summary>
            public const string SuscripcionObtenerCheckout = "EndpointOperations.SuscripcionObtenerCheckout";

            /// <summary>Mensaje SuscripcionVerificarPago.</summary>
            public const string SuscripcionVerificarPago = "EndpointOperations.SuscripcionVerificarPago";

            /// <summary>Mensaje SuscripcionConciliarPago.</summary>
            public const string SuscripcionConciliarPago = "EndpointOperations.SuscripcionConciliarPago";

            /// <summary>Mensaje SuscripcionCrearCargo.</summary>
            public const string SuscripcionCrearCargo = "EndpointOperations.SuscripcionCrearCargo";

            /// <summary>Mensaje SuscripcionPrepararSesionIzipay.</summary>
            public const string SuscripcionPrepararSesionIzipay = "EndpointOperations.SuscripcionPrepararSesionIzipay";

            /// <summary>Mensaje SuscripcionConsultarIzipay.</summary>
            public const string SuscripcionConsultarIzipay = "EndpointOperations.SuscripcionConsultarIzipay";

            /// <summary>Mensaje SuscripcionContinuarCargo.</summary>
            public const string SuscripcionContinuarCargo = "EndpointOperations.SuscripcionContinuarCargo";

            /// <summary>Mensaje SuscripcionConsultarCargo.</summary>
            public const string SuscripcionConsultarCargo = "EndpointOperations.SuscripcionConsultarCargo";

            /// <summary>Mensaje SuscripcionRegistrarVoucher.</summary>
            public const string SuscripcionRegistrarVoucher = "EndpointOperations.SuscripcionRegistrarVoucher";

            /// <summary>Mensaje SuscripcionObtenerVoucher.</summary>
            public const string SuscripcionObtenerVoucher = "EndpointOperations.SuscripcionObtenerVoucher";

            /// <summary>Mensaje TarjetasPagoCondiciones.</summary>
            public const string TarjetasPagoCondiciones = "EndpointOperations.TarjetasPagoCondiciones";

            /// <summary>Mensaje TarjetasPagoListar.</summary>
            public const string TarjetasPagoListar = "EndpointOperations.TarjetasPagoListar";

            /// <summary>Mensaje TarjetasPagoRegistrar.</summary>
            public const string TarjetasPagoRegistrar = "EndpointOperations.TarjetasPagoRegistrar";

            /// <summary>Mensaje TarjetasPagoAceptacion.</summary>
            public const string TarjetasPagoAceptacion = "EndpointOperations.TarjetasPagoAceptacion";

            /// <summary>Mensaje TarjetasPagoDeshabilitar.</summary>
            public const string TarjetasPagoDeshabilitar = "EndpointOperations.TarjetasPagoDeshabilitar";

            /// <summary>Mensaje TarjetasPagoEliminarEnProveedor.</summary>
            public const string TarjetasPagoEliminarEnProveedor = "EndpointOperations.TarjetasPagoEliminarEnProveedor";


            /// <summary>Mensaje ApiKeysListar.</summary>
            public const string ApiKeysListar = "EndpointOperations.ApiKeysListar";

            /// <summary>Mensaje ApiKeysCrear.</summary>
            public const string ApiKeysCrear = "EndpointOperations.ApiKeysCrear";

            /// <summary>Mensaje ApiKeysRevocar.</summary>
            public const string ApiKeysRevocar = "EndpointOperations.ApiKeysRevocar";

            /// <summary>Mensaje AuditoriaEmpresaListar.</summary>
            public const string AuditoriaEmpresaListar = "EndpointOperations.AuditoriaEmpresaListar";

            /// <summary>Mensaje CatalogoProductosBuscarProductos.</summary>
            public const string CatalogoProductosBuscarProductos = "EndpointOperations.CatalogoProductosBuscarProductos";

            /// <summary>Mensaje CatalogoProductosValidarProducto.</summary>
            public const string CatalogoProductosValidarProducto = "EndpointOperations.CatalogoProductosValidarProducto";

            /// <summary>Mensaje CatalogosObtener.</summary>
            public const string CatalogosObtener = "EndpointOperations.CatalogosObtener";

            /// <summary>Mensaje CatalogoUbigeosBuscarUbigeos.</summary>
            public const string CatalogoUbigeosBuscarUbigeos = "EndpointOperations.CatalogoUbigeosBuscarUbigeos";

            /// <summary>Mensaje CredencialesEmpresaObtener.</summary>
            public const string CredencialesEmpresaObtener = "EndpointOperations.CredencialesEmpresaObtener";

            /// <summary>Mensaje CredencialesEmpresaGuardar.</summary>
            public const string CredencialesEmpresaGuardar = "EndpointOperations.CredencialesEmpresaGuardar";

            /// <summary>Mensaje LotesListar.</summary>
            public const string LotesListar = "EndpointOperations.LotesListar";

            /// <summary>Mensaje LotesObtener.</summary>
            public const string LotesObtener = "EndpointOperations.LotesObtener";

            /// <summary>Mensaje MiPerfilObtener.</summary>
            public const string MiPerfilObtener = "EndpointOperations.MiPerfilObtener";

            /// <summary>Mensaje MiPerfilActualizar.</summary>
            public const string MiPerfilActualizar = "EndpointOperations.MiPerfilActualizar";

            /// <summary>Mensaje PanelObtenerEmpresa.</summary>
            public const string PanelObtenerEmpresa = "EndpointOperations.PanelObtenerEmpresa";

            /// <summary>Mensaje PanelObtenerMultiempresa.</summary>
            public const string PanelObtenerMultiempresa = "EndpointOperations.PanelObtenerMultiempresa";

            /// <summary>Mensaje PanelObtenerVentas.</summary>
            public const string PanelObtenerVentas = "EndpointOperations.PanelObtenerVentas";

            /// <summary>Mensaje PlataformaAccesoListar.</summary>
            public const string PlataformaAccesoListar = "EndpointOperations.PlataformaAccesoListar";

            /// <summary>Mensaje PlataformaAuditoriaAuditoria.</summary>
            public const string PlataformaAuditoriaAuditoria = "EndpointOperations.PlataformaAuditoriaAuditoria";

            /// <summary>Mensaje PlataformaAuditoriaEventosTecnicos.</summary>
            public const string PlataformaAuditoriaEventosTecnicos = "EndpointOperations.PlataformaAuditoriaEventosTecnicos";

            /// <summary>Mensaje PlataformaCuponesListar.</summary>
            public const string PlataformaCuponesListar = "EndpointOperations.PlataformaCuponesListar";

            /// <summary>Mensaje PlataformaCuponesCrear.</summary>
            public const string PlataformaCuponesCrear = "EndpointOperations.PlataformaCuponesCrear";

            /// <summary>Mensaje PlataformaCuponesDesactivar.</summary>
            public const string PlataformaCuponesDesactivar = "EndpointOperations.PlataformaCuponesDesactivar";

            /// <summary>Mensaje PlataformaDestinosTransferenciaListar.</summary>
            public const string PlataformaDestinosTransferenciaListar = "EndpointOperations.PlataformaDestinosTransferenciaListar";

            /// <summary>Mensaje PlataformaDestinosTransferenciaCrear.</summary>
            public const string PlataformaDestinosTransferenciaCrear = "EndpointOperations.PlataformaDestinosTransferenciaCrear";

            /// <summary>Mensaje PlataformaDestinosTransferenciaDesactivar.</summary>
            public const string PlataformaDestinosTransferenciaDesactivar = "EndpointOperations.PlataformaDestinosTransferenciaDesactivar";

            /// <summary>Mensaje PlataformaEntidadesFinancierasListar.</summary>
            public const string PlataformaEntidadesFinancierasListar = "EndpointOperations.PlataformaEntidadesFinancierasListar";

            /// <summary>Mensaje PlataformaEntidadesFinancierasCrear.</summary>
            public const string PlataformaEntidadesFinancierasCrear = "EndpointOperations.PlataformaEntidadesFinancierasCrear";

            /// <summary>Mensaje PlataformaEntidadesFinancierasActualizar.</summary>
            public const string PlataformaEntidadesFinancierasActualizar = "EndpointOperations.PlataformaEntidadesFinancierasActualizar";

            /// <summary>Mensaje PlataformaPermisosListar.</summary>
            public const string PlataformaPermisosListar = "EndpointOperations.PlataformaPermisosListar";

            /// <summary>Mensaje PlataformaPermisosCambiar.</summary>
            public const string PlataformaPermisosCambiar = "EndpointOperations.PlataformaPermisosCambiar";

            /// <summary>Mensaje PlataformaPlanesListar.</summary>
            public const string PlataformaPlanesListar = "EndpointOperations.PlataformaPlanesListar";

            /// <summary>Mensaje PlataformaPlanesActualizar.</summary>
            public const string PlataformaPlanesActualizar = "EndpointOperations.PlataformaPlanesActualizar";

            /// <summary>Mensaje PlataformaPlanesActualizarBeneficios.</summary>
            public const string PlataformaPlanesActualizarBeneficios = "EndpointOperations.PlataformaPlanesActualizarBeneficios";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoCerrar.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoCerrar = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoCerrar";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoProponer.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoProponer = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoProponer";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoListar.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoListar = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoListar";

            /// <summary>Mensaje PlataformaVouchersListar.</summary>
            public const string PlataformaVouchersListar = "EndpointOperations.PlataformaVouchersListar";

            /// <summary>Mensaje PlataformaVouchersListarResueltos.</summary>
            public const string PlataformaVouchersListarResueltos = "EndpointOperations.PlataformaVouchersListarResueltos";

            /// <summary>Mensaje PlataformaVouchersResolver.</summary>
            public const string PlataformaVouchersResolver = "EndpointOperations.PlataformaVouchersResolver";

            /// <summary>Mensaje RenovacionAutorizacionCondiciones.</summary>
            public const string RenovacionAutorizacionCondiciones = "EndpointOperations.RenovacionAutorizacionCondiciones";

            /// <summary>Mensaje RenovacionAutorizacionProyectar.</summary>
            public const string RenovacionAutorizacionProyectar = "EndpointOperations.RenovacionAutorizacionProyectar";

            /// <summary>Mensaje RenovacionAutorizacionObtener.</summary>
            public const string RenovacionAutorizacionObtener = "EndpointOperations.RenovacionAutorizacionObtener";

            /// <summary>Mensaje RenovacionAutorizacionAutorizar.</summary>
            public const string RenovacionAutorizacionAutorizar = "EndpointOperations.RenovacionAutorizacionAutorizar";

            /// <summary>Mensaje RenovacionAutorizacionRevocar.</summary>
            public const string RenovacionAutorizacionRevocar = "EndpointOperations.RenovacionAutorizacionRevocar";

        }

        /// <summary>Mensajes de empresas y comprobantes de pago.</summary>
        public static class CompanyAndVoucher
        {
            /// <summary>Mensaje RequiredLegalName.</summary>
            public const string RequiredLegalName = "CompanyAndVoucher.RequiredLegalName";

            /// <summary>Mensaje RequiredAddress.</summary>
            public const string RequiredAddress = "CompanyAndVoucher.RequiredAddress";

            /// <summary>Mensaje VoucherRejected.</summary>
            public const string VoucherRejected = "CompanyAndVoucher.VoucherRejected";

            /// <summary>Mensaje VoucherAlreadyExists.</summary>
            public const string VoucherAlreadyExists = "CompanyAndVoucher.VoucherAlreadyExists";

        }

        /// <summary>Mensajes de notificaciones por correo.</summary>
        public static class NotificationEmail
        {
            /// <summary>Mensaje CertificateTitle.</summary>
            public const string CertificateTitle = "NotificationEmail.CertificateTitle";

            /// <summary>Mensaje Day.</summary>
            public const string Day = "NotificationEmail.Day";

            /// <summary>Mensaje Days.</summary>
            public const string Days = "NotificationEmail.Days";

            /// <summary>Mensaje CertificateExpiresToday.</summary>
            public const string CertificateExpiresToday = "NotificationEmail.CertificateExpiresToday";

            /// <summary>Mensaje CertificateExpiresIn.</summary>
            public const string CertificateExpiresIn = "NotificationEmail.CertificateExpiresIn";

            /// <summary>Mensaje SupportHtml.</summary>
            public const string SupportHtml = "NotificationEmail.SupportHtml";

        }

        /// <summary>Mensajes de operaciones de comprobantes y guías.</summary>
        public static class DocumentOperations
        {
            /// <summary>Mensaje DocumentProcessed.</summary>
            public const string DocumentProcessed = "DocumentOperations.DocumentProcessed";

            /// <summary>Mensaje DocumentsListed.</summary>
            public const string DocumentsListed = "DocumentOperations.DocumentsListed";

            /// <summary>Mensaje AdvancesListed.</summary>
            public const string AdvancesListed = "DocumentOperations.AdvancesListed";

            /// <summary>Mensaje DocumentRetrieved.</summary>
            public const string DocumentRetrieved = "DocumentOperations.DocumentRetrieved";

            /// <summary>Mensaje NotesListed.</summary>
            public const string NotesListed = "DocumentOperations.NotesListed";

            /// <summary>Mensaje ResendProcessed.</summary>
            public const string ResendProcessed = "DocumentOperations.ResendProcessed";

            /// <summary>Mensaje CancellationRequested.</summary>
            public const string CancellationRequested = "DocumentOperations.CancellationRequested";

            /// <summary>Mensaje GuideCreated.</summary>
            public const string GuideCreated = "DocumentOperations.GuideCreated";

            /// <summary>Mensaje GuidesListed.</summary>
            public const string GuidesListed = "DocumentOperations.GuidesListed";

            /// <summary>Mensaje GuideRetrieved.</summary>
            public const string GuideRetrieved = "DocumentOperations.GuideRetrieved";

            /// <summary>Mensaje GuideProcessed.</summary>
            public const string GuideProcessed = "DocumentOperations.GuideProcessed";

            /// <summary>Mensaje ShareLinkCreated.</summary>
            public const string ShareLinkCreated = "DocumentOperations.ShareLinkCreated";

            /// <summary>Mensaje EmailRequestProcessed.</summary>
            public const string EmailRequestProcessed = "DocumentOperations.EmailRequestProcessed";

        }

        /// <summary>Plantillas de EmailTemplates.</summary>
        public static class EmailTemplates
        {
            /// <summary>Plantilla CodeExpiration.</summary>
            public const string CodeExpiration = "EmailTemplates.CodeExpiration";

            /// <summary>Plantilla SupportText.</summary>
            public const string SupportText = "EmailTemplates.SupportText";

        }

        /// <summary>Plantillas de SoapTemplates.</summary>
        public static class SoapTemplates
        {
            /// <summary>Plantilla InvalidXml.</summary>
            public const string InvalidXml = "SoapTemplates.InvalidXml";

            /// <summary>Plantilla MissingResponse.</summary>
            public const string MissingResponse = "SoapTemplates.MissingResponse";

            /// <summary>Plantilla HttpError.</summary>
            public const string HttpError = "SoapTemplates.HttpError";

            /// <summary>Plantilla Timeout.</summary>
            public const string Timeout = "SoapTemplates.Timeout";

            /// <summary>Plantilla ConnectionFailed.</summary>
            public const string ConnectionFailed = "SoapTemplates.ConnectionFailed";

        }

        /// <summary>Códigos de ControllerValidation.</summary>
        public static class ControllerValidation
        {
            /// <summary>Código de contraseña incorrecta.</summary>
            public const string Message004 = "ControllerValidation.Message004";

            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "ControllerValidation.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "ControllerValidation.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "ControllerValidation.Message003";

        }

        /// <summary>Códigos de SeriesLabels.</summary>
        public static class SeriesLabels
        {
            /// <summary>Código del formato de series de guías.</summary>
            public const string GuideFormat = "SeriesLabels.GuideFormat";

            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "SeriesLabels.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "SeriesLabels.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "SeriesLabels.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "SeriesLabels.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "SeriesLabels.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "SeriesLabels.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "SeriesLabels.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "SeriesLabels.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "SeriesLabels.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "SeriesLabels.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "SeriesLabels.Message011";

        }

        /// <summary>Mensajes adicionales para operaciones comerciales.</summary>
        public static class AdditionalMessages
        {
            /// <summary>Mensaje MissingSunatCredentials.</summary>
            public const string MissingSunatCredentials = "AdditionalMessages.MissingSunatCredentials";

            /// <summary>Mensaje RetriesExhausted.</summary>
            public const string RetriesExhausted = "AdditionalMessages.RetriesExhausted";

            /// <summary>Mensaje TaxStatus.</summary>
            public const string TaxStatus = "AdditionalMessages.TaxStatus";

            /// <summary>Mensaje TaxCondition.</summary>
            public const string TaxCondition = "AdditionalMessages.TaxCondition";

            /// <summary>Mensaje RucWarning.</summary>
            public const string RucWarning = "AdditionalMessages.RucWarning";

            /// <summary>Mensaje CreditNoteExceeds.</summary>
            public const string CreditNoteExceeds = "AdditionalMessages.CreditNoteExceeds";

        }

        /// <summary>Códigos DocumentMessages.</summary>
        public static class DocumentMessages
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "DocumentMessages.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "DocumentMessages.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "DocumentMessages.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "DocumentMessages.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "DocumentMessages.Message005";

        }

        /// <summary>Códigos SupportMessages.</summary>
        public static class SupportMessages
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "SupportMessages.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "SupportMessages.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "SupportMessages.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "SupportMessages.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "SupportMessages.Message005";

        }

        /// <summary>Códigos AccessMessages.</summary>
        public static class AccessMessages
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "AccessMessages.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "AccessMessages.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "AccessMessages.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "AccessMessages.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "AccessMessages.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "AccessMessages.Message006";

        }

        /// <summary>Códigos EmailContent.</summary>
        public static class EmailContent
        {
            /// <summary>Texto del enlace para revisar una alerta.</summary>
            public const string Review = "EmailContent.Review";

            /// <summary>Mensaje RecoveryPurpose.</summary>
            public const string RecoveryPurpose = "EmailContent.RecoveryPurpose";

            /// <summary>Mensaje ConfirmationPurpose.</summary>
            public const string ConfirmationPurpose = "EmailContent.ConfirmationPurpose";

            /// <summary>Mensaje OtherPurpose.</summary>
            public const string OtherPurpose = "EmailContent.OtherPurpose";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "EmailContent.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "EmailContent.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "EmailContent.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "EmailContent.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "EmailContent.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "EmailContent.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "EmailContent.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "EmailContent.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "EmailContent.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "EmailContent.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "EmailContent.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "EmailContent.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "EmailContent.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "EmailContent.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "EmailContent.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "EmailContent.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "EmailContent.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "EmailContent.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "EmailContent.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "EmailContent.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "EmailContent.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "EmailContent.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "EmailContent.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "EmailContent.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "EmailContent.Message025";

        }

        /// <summary>Plantillas de mensajes de SUNAT.</summary>
        public static class SunatTemplates
        {
            /// <summary>Plantilla AcceptedWithObservations.</summary>
            public const string AcceptedWithObservations = "SunatTemplates.AcceptedWithObservations";

            /// <summary>Plantilla HttpError.</summary>
            public const string HttpError = "SunatTemplates.HttpError";

            /// <summary>Plantilla UnknownCode.</summary>
            public const string UnknownCode = "SunatTemplates.UnknownCode";

            /// <summary>Plantilla CodeDescription.</summary>
            public const string CodeDescription = "SunatTemplates.CodeDescription";

        }

        /// <summary>Códigos de mensajes del envío a SUNAT.</summary>
        public static class Sunat
        {
            /// <summary>Mensaje Message035.</summary>
            public const string Message035 = "Sunat.Message035";

            /// <summary>Mensaje Message036.</summary>
            public const string Message036 = "Sunat.Message036";

            /// <summary>Mensaje Message037.</summary>
            public const string Message037 = "Sunat.Message037";

            /// <summary>Mensaje Message038.</summary>
            public const string Message038 = "Sunat.Message038";

            /// <summary>Mensaje Message039.</summary>
            public const string Message039 = "Sunat.Message039";

            /// <summary>Mensaje Message040.</summary>
            public const string Message040 = "Sunat.Message040";

            /// <summary>Mensaje Message041.</summary>
            public const string Message041 = "Sunat.Message041";

            /// <summary>Mensaje Message042.</summary>
            public const string Message042 = "Sunat.Message042";

            /// <summary>Mensaje Message043.</summary>
            public const string Message043 = "Sunat.Message043";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "Sunat.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "Sunat.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "Sunat.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "Sunat.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "Sunat.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "Sunat.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "Sunat.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "Sunat.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "Sunat.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "Sunat.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "Sunat.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "Sunat.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "Sunat.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "Sunat.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "Sunat.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "Sunat.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "Sunat.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "Sunat.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "Sunat.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "Sunat.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "Sunat.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "Sunat.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "Sunat.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "Sunat.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "Sunat.Message025";

            /// <summary>Código del mensaje Message026.</summary>
            public const string Message026 = "Sunat.Message026";

            /// <summary>Código del mensaje Message027.</summary>
            public const string Message027 = "Sunat.Message027";

            /// <summary>Código del mensaje Message028.</summary>
            public const string Message028 = "Sunat.Message028";

            /// <summary>Código del mensaje Message029.</summary>
            public const string Message029 = "Sunat.Message029";

            /// <summary>Código del mensaje Message030.</summary>
            public const string Message030 = "Sunat.Message030";

            /// <summary>Código del mensaje Message031.</summary>
            public const string Message031 = "Sunat.Message031";

            /// <summary>Código del mensaje Message032.</summary>
            public const string Message032 = "Sunat.Message032";

            /// <summary>Código del mensaje Message033.</summary>
            public const string Message033 = "Sunat.Message033";

            /// <summary>Código del mensaje Message034.</summary>
            public const string Message034 = "Sunat.Message034";

        }

        /// <summary>Códigos de mensajes dinámicos.</summary>
        public static class Dynamic
        {
            /// <summary>Código de MaximumDays.</summary>
            public const string MaximumDays = "Dynamic.MaximumDays";

            /// <summary>Código de SeriesNotConfigured.</summary>
            public const string SeriesNotConfigured = "Dynamic.SeriesNotConfigured";

            /// <summary>Código de SeriesInactive.</summary>
            public const string SeriesInactive = "Dynamic.SeriesInactive";

            /// <summary>Código de ChooseCurrency.</summary>
            public const string ChooseCurrency = "Dynamic.ChooseCurrency";

            /// <summary>Código de MaximumItems.</summary>
            public const string MaximumItems = "Dynamic.MaximumItems";

            /// <summary>Código de PermissionNotFound.</summary>
            public const string PermissionNotFound = "Dynamic.PermissionNotFound";

            /// <summary>Código de SeriesAlreadyExists.</summary>
            public const string SeriesAlreadyExists = "Dynamic.SeriesAlreadyExists";


            /// <summary>Código del dato obligatorio.</summary>
            public const string EnterValue = "Dynamic.EnterValue";

            /// <summary>Código del límite de caracteres.</summary>
            public const string MaximumCharacters = "Dynamic.MaximumCharacters";

            /// <summary>No se encontró el distrito del punto de traslado.</summary>
            public const string DistrictNotFound = "Dynamic.DistrictNotFound";
        }

        /// <summary>Códigos de mensajes de proveedores.</summary>
        public static class ProviderMessages
        {
            /// <summary>Código DocumentAccepted.</summary>
            public const string DocumentAccepted = "ProviderMessages.DocumentAccepted";

            /// <summary>Código GuideRejected.</summary>
            public const string GuideRejected = "ProviderMessages.GuideRejected";

            /// <summary>Código NoErrorDetail.</summary>
            public const string NoErrorDetail = "ProviderMessages.NoErrorDetail";

            /// <summary>Código AdditionalAuthentication.</summary>
            public const string AdditionalAuthentication = "ProviderMessages.AdditionalAuthentication";

            /// <summary>Código IncompleteCharge.</summary>
            public const string IncompleteCharge = "ProviderMessages.IncompleteCharge";

            /// <summary>Código NotAvailable.</summary>
            public const string NotAvailable = "ProviderMessages.NotAvailable";

        }

        /// <summary>Códigos de SecurityActivity.</summary>
        public static class SecurityActivity
        {
            /// <summary>Código SignedIn.</summary>
            public const string SignedIn = "SecurityActivity.SignedIn";

            /// <summary>Código NewDevice.</summary>
            public const string NewDevice = "SecurityActivity.NewDevice";

            /// <summary>Código IncorrectCode.</summary>
            public const string IncorrectCode = "SecurityActivity.IncorrectCode";

            /// <summary>Código IncorrectCredential.</summary>
            public const string IncorrectCredential = "SecurityActivity.IncorrectCredential";

            /// <summary>Código AccountLocked.</summary>
            public const string AccountLocked = "SecurityActivity.AccountLocked";

            /// <summary>Código CredentialChanged.</summary>
            public const string CredentialChanged = "SecurityActivity.CredentialChanged";

            /// <summary>Código EmailConfirmed.</summary>
            public const string EmailConfirmed = "SecurityActivity.EmailConfirmed";

            /// <summary>Código MfaEnabled.</summary>
            public const string MfaEnabled = "SecurityActivity.MfaEnabled";

            /// <summary>Código MfaDisabled.</summary>
            public const string MfaDisabled = "SecurityActivity.MfaDisabled";

            /// <summary>Código RecoveryCodesCreated.</summary>
            public const string RecoveryCodesCreated = "SecurityActivity.RecoveryCodesCreated";

            /// <summary>Código Reauthenticated.</summary>
            public const string Reauthenticated = "SecurityActivity.Reauthenticated";

            /// <summary>Código PhoneVerified.</summary>
            public const string PhoneVerified = "SecurityActivity.PhoneVerified";

            /// <summary>Código AccessRestored.</summary>
            public const string AccessRestored = "SecurityActivity.AccessRestored";

            /// <summary>Código SecurityChange.</summary>
            public const string SecurityChange = "SecurityActivity.SecurityChange";

        }

        /// <summary>Códigos de CustomerValidation.</summary>
        public static class CustomerValidation
        {
            /// <summary>Código InvalidRuc.</summary>
            public const string InvalidRuc = "CustomerValidation.InvalidRuc";

            /// <summary>Código RucLength.</summary>
            public const string RucLength = "CustomerValidation.RucLength";

            /// <summary>Código DniLength.</summary>
            public const string DniLength = "CustomerValidation.DniLength";

            /// <summary>Código DocumentCharacters.</summary>
            public const string DocumentCharacters = "CustomerValidation.DocumentCharacters";

        }

        /// <summary>Códigos de la categoría AdvanceInvoice.</summary>
        public static class AdvanceInvoice
        {
            /// <summary>Código de NotAccepted.</summary>
            public const string NotAccepted = "AdvanceInvoice.NotAccepted";

            /// <summary>Código de DifferentCurrency.</summary>
            public const string DifferentCurrency = "AdvanceInvoice.DifferentCurrency";

            /// <summary>Código de AlreadyApplied.</summary>
            public const string AlreadyApplied = "AdvanceInvoice.AlreadyApplied";


            /// <summary>Código del mensaje Invalid.</summary>
            public const string Invalid = "AdvanceInvoice.Invalid";

        }

        /// <summary>Códigos de la categoría Authentication.</summary>
        public static class Authentication
        {
            /// <summary>Código del bloqueo temporal de la cuenta.</summary>
            public const string AccountLocked = "Authentication.AccountLocked";

            /// <summary>Mensaje SecondFactorRequired.</summary>
            public const string SecondFactorRequired = "Authentication.SecondFactorRequired";

            /// <summary>Mensaje EmailInstructionsRequested.</summary>
            public const string EmailInstructionsRequested = "Authentication.EmailInstructionsRequested";

            /// <summary>Mensaje PhoneCodeRequested.</summary>
            public const string PhoneCodeRequested = "Authentication.PhoneCodeRequested";


            /// <summary>Código del mensaje AccountInactive.</summary>
            public const string AccountInactive = "Authentication.AccountInactive";

            /// <summary>Código del mensaje CompanyAccessDenied.</summary>
            public const string CompanyAccessDenied = "Authentication.CompanyAccessDenied";

            /// <summary>Código del mensaje EmailAlreadyRegistered.</summary>
            public const string EmailAlreadyRegistered = "Authentication.EmailAlreadyRegistered";

            /// <summary>Código del mensaje EmailUnconfirmed.</summary>
            public const string EmailUnconfirmed = "Authentication.EmailUnconfirmed";

            /// <summary>Código del mensaje InvalidCredentials.</summary>
            public const string InvalidCredentials = "Authentication.InvalidCredentials";

            /// <summary>Código del mensaje InvalidSecondFactor.</summary>
            public const string InvalidSecondFactor = "Authentication.InvalidSecondFactor";

            /// <summary>Código del mensaje PhoneBackupUnavailable.</summary>
            public const string PhoneBackupUnavailable = "Authentication.PhoneBackupUnavailable";

            /// <summary>Código del mensaje SessionExpired.</summary>
            public const string SessionExpired = "Authentication.SessionExpired";

            /// <summary>Código del mensaje SessionReplaced.</summary>
            public const string SessionReplaced = "Authentication.SessionReplaced";

        }

        /// <summary>Códigos de la categoría Availability.</summary>
        public static class Availability
        {
            /// <summary>Mensaje PlanConsultationFailed.</summary>
            public const string PlanConsultationFailed = "Availability.PlanConsultationFailed";

            /// <summary>Mensaje RenewalConsultationFailed.</summary>
            public const string RenewalConsultationFailed = "Availability.RenewalConsultationFailed";


            /// <summary>Código del mensaje CheckAuthenticatorClock.</summary>
            public const string CheckAuthenticatorClock = "Availability.CheckAuthenticatorClock";

            /// <summary>Código del mensaje DocumentCdrUnavailable.</summary>
            public const string DocumentCdrUnavailable = "Availability.DocumentCdrUnavailable";

            /// <summary>Código del mensaje DocumentXmlUnavailable.</summary>
            public const string DocumentXmlUnavailable = "Availability.DocumentXmlUnavailable";

            /// <summary>Código del mensaje GuideCdrUnavailable.</summary>
            public const string GuideCdrUnavailable = "Availability.GuideCdrUnavailable";

            /// <summary>Código del mensaje GuideXmlUnavailable.</summary>
            public const string GuideXmlUnavailable = "Availability.GuideXmlUnavailable";

            /// <summary>Código del mensaje InvalidSeriesFormat.</summary>
            public const string InvalidSeriesFormat = "Availability.InvalidSeriesFormat";

            /// <summary>Código del mensaje PlanUnavailable.</summary>
            public const string PlanUnavailable = "Availability.PlanUnavailable";

            /// <summary>Código del mensaje RenewalCalculationFailed.</summary>
            public const string RenewalCalculationFailed = "Availability.RenewalCalculationFailed";

            /// <summary>Código del mensaje SunatCredentialsRequired.</summary>
            public const string SunatCredentialsRequired = "Availability.SunatCredentialsRequired";

        }

        /// <summary>Códigos de la categoría BusinessErrors.</summary>
        public static class BusinessErrors
        {
            /// <summary>Código del mensaje Conflict001.</summary>
            public const string Conflict001 = "BusinessErrors.Conflict001";

            /// <summary>Código del mensaje Conflict002.</summary>
            public const string Conflict002 = "BusinessErrors.Conflict002";

            /// <summary>Código del mensaje Conflict003.</summary>
            public const string Conflict003 = "BusinessErrors.Conflict003";

            /// <summary>Código del mensaje Conflict004.</summary>
            public const string Conflict004 = "BusinessErrors.Conflict004";

            /// <summary>Código del mensaje Conflict005.</summary>
            public const string Conflict005 = "BusinessErrors.Conflict005";

            /// <summary>Código del mensaje Conflict006.</summary>
            public const string Conflict006 = "BusinessErrors.Conflict006";

            /// <summary>Código del mensaje Conflict007.</summary>
            public const string Conflict007 = "BusinessErrors.Conflict007";

            /// <summary>Código del mensaje Conflict008.</summary>
            public const string Conflict008 = "BusinessErrors.Conflict008";

            /// <summary>Código del mensaje Conflict009.</summary>
            public const string Conflict009 = "BusinessErrors.Conflict009";

            /// <summary>Código del mensaje Conflict010.</summary>
            public const string Conflict010 = "BusinessErrors.Conflict010";

            /// <summary>Código del mensaje Conflict011.</summary>
            public const string Conflict011 = "BusinessErrors.Conflict011";

            /// <summary>Código del mensaje Conflict012.</summary>
            public const string Conflict012 = "BusinessErrors.Conflict012";

            /// <summary>Código del mensaje Conflict013.</summary>
            public const string Conflict013 = "BusinessErrors.Conflict013";

            /// <summary>Código del mensaje Conflict014.</summary>
            public const string Conflict014 = "BusinessErrors.Conflict014";

            /// <summary>Código del mensaje Conflict015.</summary>
            public const string Conflict015 = "BusinessErrors.Conflict015";

            /// <summary>Código del mensaje Conflict016.</summary>
            public const string Conflict016 = "BusinessErrors.Conflict016";

            /// <summary>Código del mensaje Conflict017.</summary>
            public const string Conflict017 = "BusinessErrors.Conflict017";

            /// <summary>Código del mensaje Conflict018.</summary>
            public const string Conflict018 = "BusinessErrors.Conflict018";

            /// <summary>Código del mensaje Conflict019.</summary>
            public const string Conflict019 = "BusinessErrors.Conflict019";

            /// <summary>Código del mensaje Conflict020.</summary>
            public const string Conflict020 = "BusinessErrors.Conflict020";

            /// <summary>Código del mensaje Conflict021.</summary>
            public const string Conflict021 = "BusinessErrors.Conflict021";

            /// <summary>Código del mensaje Conflict022.</summary>
            public const string Conflict022 = "BusinessErrors.Conflict022";

            /// <summary>Código del mensaje Conflict023.</summary>
            public const string Conflict023 = "BusinessErrors.Conflict023";

            /// <summary>Código del mensaje Conflict024.</summary>
            public const string Conflict024 = "BusinessErrors.Conflict024";

            /// <summary>Código del mensaje Conflict025.</summary>
            public const string Conflict025 = "BusinessErrors.Conflict025";

            /// <summary>Código del mensaje Conflict026.</summary>
            public const string Conflict026 = "BusinessErrors.Conflict026";

            /// <summary>Código del mensaje Conflict027.</summary>
            public const string Conflict027 = "BusinessErrors.Conflict027";

            /// <summary>Código del mensaje Conflict028.</summary>
            public const string Conflict028 = "BusinessErrors.Conflict028";

            /// <summary>Código del mensaje Conflict029.</summary>
            public const string Conflict029 = "BusinessErrors.Conflict029";

            /// <summary>Código del mensaje Conflict030.</summary>
            public const string Conflict030 = "BusinessErrors.Conflict030";

            /// <summary>Código del mensaje Conflict031.</summary>
            public const string Conflict031 = "BusinessErrors.Conflict031";

            /// <summary>Código del mensaje Conflict032.</summary>
            public const string Conflict032 = "BusinessErrors.Conflict032";

            /// <summary>Código del mensaje Conflict033.</summary>
            public const string Conflict033 = "BusinessErrors.Conflict033";

            /// <summary>Código del mensaje Conflict034.</summary>
            public const string Conflict034 = "BusinessErrors.Conflict034";

            /// <summary>Código del mensaje Conflict035.</summary>
            public const string Conflict035 = "BusinessErrors.Conflict035";

            /// <summary>Código del mensaje Conflict036.</summary>
            public const string Conflict036 = "BusinessErrors.Conflict036";

            /// <summary>Código del mensaje Conflict037.</summary>
            public const string Conflict037 = "BusinessErrors.Conflict037";

            /// <summary>Código del mensaje Conflict038.</summary>
            public const string Conflict038 = "BusinessErrors.Conflict038";

            /// <summary>Código del mensaje Conflict039.</summary>
            public const string Conflict039 = "BusinessErrors.Conflict039";

            /// <summary>Código del mensaje Conflict040.</summary>
            public const string Conflict040 = "BusinessErrors.Conflict040";

            /// <summary>Código del mensaje Conflict041.</summary>
            public const string Conflict041 = "BusinessErrors.Conflict041";

            /// <summary>Código del mensaje Conflict042.</summary>
            public const string Conflict042 = "BusinessErrors.Conflict042";

            /// <summary>Código del mensaje Conflict043.</summary>
            public const string Conflict043 = "BusinessErrors.Conflict043";

            /// <summary>Código del mensaje Conflict044.</summary>
            public const string Conflict044 = "BusinessErrors.Conflict044";

            /// <summary>Código del mensaje Conflict045.</summary>
            public const string Conflict045 = "BusinessErrors.Conflict045";

            /// <summary>Código del mensaje Conflict046.</summary>
            public const string Conflict046 = "BusinessErrors.Conflict046";

            /// <summary>Código del mensaje Conflict047.</summary>
            public const string Conflict047 = "BusinessErrors.Conflict047";

            /// <summary>Código del mensaje Conflict048.</summary>
            public const string Conflict048 = "BusinessErrors.Conflict048";

            /// <summary>Código del mensaje Conflict049.</summary>
            public const string Conflict049 = "BusinessErrors.Conflict049";

            /// <summary>Código del mensaje Conflict050.</summary>
            public const string Conflict050 = "BusinessErrors.Conflict050";

            /// <summary>Código del mensaje Conflict051.</summary>
            public const string Conflict051 = "BusinessErrors.Conflict051";

            /// <summary>Código del mensaje Conflict052.</summary>
            public const string Conflict052 = "BusinessErrors.Conflict052";

            /// <summary>Código del mensaje Conflict053.</summary>
            public const string Conflict053 = "BusinessErrors.Conflict053";

            /// <summary>Código del mensaje Conflict054.</summary>
            public const string Conflict054 = "BusinessErrors.Conflict054";

            /// <summary>Código del mensaje Conflict055.</summary>
            public const string Conflict055 = "BusinessErrors.Conflict055";

            /// <summary>Código del mensaje Conflict056.</summary>
            public const string Conflict056 = "BusinessErrors.Conflict056";

            /// <summary>Código del mensaje Conflict057.</summary>
            public const string Conflict057 = "BusinessErrors.Conflict057";

            /// <summary>Código del mensaje Conflict058.</summary>
            public const string Conflict058 = "BusinessErrors.Conflict058";

            /// <summary>Código del mensaje Conflict059.</summary>
            public const string Conflict059 = "BusinessErrors.Conflict059";

            /// <summary>Código del mensaje Conflict060.</summary>
            public const string Conflict060 = "BusinessErrors.Conflict060";

            /// <summary>Código del mensaje Conflict061.</summary>
            public const string Conflict061 = "BusinessErrors.Conflict061";

            /// <summary>Código del mensaje Conflict062.</summary>
            public const string Conflict062 = "BusinessErrors.Conflict062";

            /// <summary>Código del mensaje Conflict063.</summary>
            public const string Conflict063 = "BusinessErrors.Conflict063";

            /// <summary>Código del mensaje Conflict064.</summary>
            public const string Conflict064 = "BusinessErrors.Conflict064";

            /// <summary>Código del mensaje Conflict065.</summary>
            public const string Conflict065 = "BusinessErrors.Conflict065";

            /// <summary>Código del mensaje Conflict066.</summary>
            public const string Conflict066 = "BusinessErrors.Conflict066";

            /// <summary>Código del mensaje Conflict067.</summary>
            public const string Conflict067 = "BusinessErrors.Conflict067";

            /// <summary>Código del mensaje Conflict068.</summary>
            public const string Conflict068 = "BusinessErrors.Conflict068";

            /// <summary>Código del mensaje Conflict069.</summary>
            public const string Conflict069 = "BusinessErrors.Conflict069";

            /// <summary>Código del mensaje Conflict070.</summary>
            public const string Conflict070 = "BusinessErrors.Conflict070";

            /// <summary>Código del mensaje Conflict071.</summary>
            public const string Conflict071 = "BusinessErrors.Conflict071";

            /// <summary>Código del mensaje Conflict072.</summary>
            public const string Conflict072 = "BusinessErrors.Conflict072";

            /// <summary>Código del mensaje Conflict073.</summary>
            public const string Conflict073 = "BusinessErrors.Conflict073";

            /// <summary>Código del mensaje Conflict074.</summary>
            public const string Conflict074 = "BusinessErrors.Conflict074";

            /// <summary>Código del mensaje Conflict075.</summary>
            public const string Conflict075 = "BusinessErrors.Conflict075";

            /// <summary>Código del mensaje Conflict076.</summary>
            public const string Conflict076 = "BusinessErrors.Conflict076";

            /// <summary>Código del mensaje Conflict077.</summary>
            public const string Conflict077 = "BusinessErrors.Conflict077";

            /// <summary>Código del mensaje Conflict078.</summary>
            public const string Conflict078 = "BusinessErrors.Conflict078";

            /// <summary>Código del mensaje Conflict079.</summary>
            public const string Conflict079 = "BusinessErrors.Conflict079";

            /// <summary>Código del mensaje Conflict080.</summary>
            public const string Conflict080 = "BusinessErrors.Conflict080";

            /// <summary>Código del mensaje Conflict081.</summary>
            public const string Conflict081 = "BusinessErrors.Conflict081";

            /// <summary>Código del mensaje Conflict082.</summary>
            public const string Conflict082 = "BusinessErrors.Conflict082";

            /// <summary>Código del mensaje Conflict083.</summary>
            public const string Conflict083 = "BusinessErrors.Conflict083";

            /// <summary>Código del mensaje Conflict084.</summary>
            public const string Conflict084 = "BusinessErrors.Conflict084";

            /// <summary>Código del mensaje Conflict085.</summary>
            public const string Conflict085 = "BusinessErrors.Conflict085";

            /// <summary>Código del mensaje Conflict086.</summary>
            public const string Conflict086 = "BusinessErrors.Conflict086";

            /// <summary>Código del mensaje Conflict087.</summary>
            public const string Conflict087 = "BusinessErrors.Conflict087";

            /// <summary>Código del mensaje Conflict088.</summary>
            public const string Conflict088 = "BusinessErrors.Conflict088";

            /// <summary>Código del mensaje Conflict089.</summary>
            public const string Conflict089 = "BusinessErrors.Conflict089";

            /// <summary>Código del mensaje Conflict090.</summary>
            public const string Conflict090 = "BusinessErrors.Conflict090";

            /// <summary>Código del mensaje Conflict091.</summary>
            public const string Conflict091 = "BusinessErrors.Conflict091";

            /// <summary>Código del mensaje Conflict092.</summary>
            public const string Conflict092 = "BusinessErrors.Conflict092";

            /// <summary>Código del mensaje Conflict093.</summary>
            public const string Conflict093 = "BusinessErrors.Conflict093";

            /// <summary>Código del mensaje Conflict094.</summary>
            public const string Conflict094 = "BusinessErrors.Conflict094";

            /// <summary>Código del mensaje Conflict095.</summary>
            public const string Conflict095 = "BusinessErrors.Conflict095";

            /// <summary>Código del mensaje Conflict096.</summary>
            public const string Conflict096 = "BusinessErrors.Conflict096";

            /// <summary>Código del mensaje Conflict097.</summary>
            public const string Conflict097 = "BusinessErrors.Conflict097";

            /// <summary>Código del mensaje Conflict098.</summary>
            public const string Conflict098 = "BusinessErrors.Conflict098";

            /// <summary>Código del mensaje Conflict099.</summary>
            public const string Conflict099 = "BusinessErrors.Conflict099";

            /// <summary>Código del mensaje Conflict100.</summary>
            public const string Conflict100 = "BusinessErrors.Conflict100";

            /// <summary>Código del mensaje Conflict101.</summary>
            public const string Conflict101 = "BusinessErrors.Conflict101";

            /// <summary>Código del mensaje Conflict102.</summary>
            public const string Conflict102 = "BusinessErrors.Conflict102";

            /// <summary>Código del mensaje Conflict103.</summary>
            public const string Conflict103 = "BusinessErrors.Conflict103";

            /// <summary>Código del mensaje Conflict104.</summary>
            public const string Conflict104 = "BusinessErrors.Conflict104";

            /// <summary>Código del mensaje Conflict105.</summary>
            public const string Conflict105 = "BusinessErrors.Conflict105";

            /// <summary>Código del mensaje Conflict106.</summary>
            public const string Conflict106 = "BusinessErrors.Conflict106";

            /// <summary>Código del mensaje Conflict107.</summary>
            public const string Conflict107 = "BusinessErrors.Conflict107";

            /// <summary>Código del mensaje Conflict108.</summary>
            public const string Conflict108 = "BusinessErrors.Conflict108";

            /// <summary>Código del mensaje Conflict109.</summary>
            public const string Conflict109 = "BusinessErrors.Conflict109";

            /// <summary>Código del mensaje Conflict110.</summary>
            public const string Conflict110 = "BusinessErrors.Conflict110";

            /// <summary>Código del mensaje Conflict111.</summary>
            public const string Conflict111 = "BusinessErrors.Conflict111";

            /// <summary>Código del mensaje Conflict112.</summary>
            public const string Conflict112 = "BusinessErrors.Conflict112";

            /// <summary>Código del mensaje Conflict113.</summary>
            public const string Conflict113 = "BusinessErrors.Conflict113";

            /// <summary>Código del mensaje Conflict114.</summary>
            public const string Conflict114 = "BusinessErrors.Conflict114";

            /// <summary>Código del mensaje Conflict115.</summary>
            public const string Conflict115 = "BusinessErrors.Conflict115";

            /// <summary>Código del mensaje Conflict116.</summary>
            public const string Conflict116 = "BusinessErrors.Conflict116";

            /// <summary>Código del mensaje Conflict117.</summary>
            public const string Conflict117 = "BusinessErrors.Conflict117";

            /// <summary>Código del mensaje Conflict118.</summary>
            public const string Conflict118 = "BusinessErrors.Conflict118";

            /// <summary>Código del mensaje Conflict119.</summary>
            public const string Conflict119 = "BusinessErrors.Conflict119";

            /// <summary>Código del mensaje Conflict120.</summary>
            public const string Conflict120 = "BusinessErrors.Conflict120";

            /// <summary>Código del mensaje Conflict121.</summary>
            public const string Conflict121 = "BusinessErrors.Conflict121";

            /// <summary>Código del mensaje Conflict122.</summary>
            public const string Conflict122 = "BusinessErrors.Conflict122";

            /// <summary>Código del mensaje Conflict123.</summary>
            public const string Conflict123 = "BusinessErrors.Conflict123";

            /// <summary>Código del mensaje Conflict124.</summary>
            public const string Conflict124 = "BusinessErrors.Conflict124";

            /// <summary>Código del mensaje Conflict125.</summary>
            public const string Conflict125 = "BusinessErrors.Conflict125";

            /// <summary>Código del mensaje Conflict126.</summary>
            public const string Conflict126 = "BusinessErrors.Conflict126";

            /// <summary>Código del mensaje Conflict127.</summary>
            public const string Conflict127 = "BusinessErrors.Conflict127";

            /// <summary>Código del mensaje Conflict128.</summary>
            public const string Conflict128 = "BusinessErrors.Conflict128";

            /// <summary>Código del mensaje Conflict129.</summary>
            public const string Conflict129 = "BusinessErrors.Conflict129";

            /// <summary>Código del mensaje Conflict130.</summary>
            public const string Conflict130 = "BusinessErrors.Conflict130";

            /// <summary>Código del mensaje Conflict131.</summary>
            public const string Conflict131 = "BusinessErrors.Conflict131";

            /// <summary>Código del mensaje Conflict132.</summary>
            public const string Conflict132 = "BusinessErrors.Conflict132";

            /// <summary>Código del mensaje Conflict133.</summary>
            public const string Conflict133 = "BusinessErrors.Conflict133";

            /// <summary>Código del mensaje Conflict134.</summary>
            public const string Conflict134 = "BusinessErrors.Conflict134";

            /// <summary>Código del mensaje Conflict135.</summary>
            public const string Conflict135 = "BusinessErrors.Conflict135";

            /// <summary>Código del mensaje Conflict136.</summary>
            public const string Conflict136 = "BusinessErrors.Conflict136";

            /// <summary>Código del mensaje Conflict137.</summary>
            public const string Conflict137 = "BusinessErrors.Conflict137";

            /// <summary>Código del mensaje Conflict138.</summary>
            public const string Conflict138 = "BusinessErrors.Conflict138";

            /// <summary>Código del mensaje Conflict139.</summary>
            public const string Conflict139 = "BusinessErrors.Conflict139";

            /// <summary>Código del mensaje Conflict140.</summary>
            public const string Conflict140 = "BusinessErrors.Conflict140";

            /// <summary>Código del mensaje Conflict141.</summary>
            public const string Conflict141 = "BusinessErrors.Conflict141";

            /// <summary>Código del mensaje Conflict142.</summary>
            public const string Conflict142 = "BusinessErrors.Conflict142";

            /// <summary>Código del mensaje Conflict143.</summary>
            public const string Conflict143 = "BusinessErrors.Conflict143";

            /// <summary>Código del mensaje Conflict144.</summary>
            public const string Conflict144 = "BusinessErrors.Conflict144";

            /// <summary>Código del mensaje Conflict145.</summary>
            public const string Conflict145 = "BusinessErrors.Conflict145";

            /// <summary>Código del mensaje Conflict146.</summary>
            public const string Conflict146 = "BusinessErrors.Conflict146";

            /// <summary>Código del mensaje Conflict147.</summary>
            public const string Conflict147 = "BusinessErrors.Conflict147";

            /// <summary>Código del mensaje Conflict148.</summary>
            public const string Conflict148 = "BusinessErrors.Conflict148";

            /// <summary>Código del mensaje Conflict149.</summary>
            public const string Conflict149 = "BusinessErrors.Conflict149";

            /// <summary>Código del mensaje Conflict150.</summary>
            public const string Conflict150 = "BusinessErrors.Conflict150";

            /// <summary>Código del mensaje Conflict151.</summary>
            public const string Conflict151 = "BusinessErrors.Conflict151";

            /// <summary>Código del mensaje Conflict152.</summary>
            public const string Conflict152 = "BusinessErrors.Conflict152";

            /// <summary>Código del mensaje Conflict153.</summary>
            public const string Conflict153 = "BusinessErrors.Conflict153";

            /// <summary>Código del mensaje Conflict154.</summary>
            public const string Conflict154 = "BusinessErrors.Conflict154";

            /// <summary>Código del mensaje Conflict155.</summary>
            public const string Conflict155 = "BusinessErrors.Conflict155";

            /// <summary>Código del mensaje Conflict156.</summary>
            public const string Conflict156 = "BusinessErrors.Conflict156";

            /// <summary>Código del mensaje Conflict157.</summary>
            public const string Conflict157 = "BusinessErrors.Conflict157";

            /// <summary>Código del mensaje Conflict158.</summary>
            public const string Conflict158 = "BusinessErrors.Conflict158";

            /// <summary>Código del mensaje Conflict159.</summary>
            public const string Conflict159 = "BusinessErrors.Conflict159";

            /// <summary>Código del mensaje Conflict160.</summary>
            public const string Conflict160 = "BusinessErrors.Conflict160";

            /// <summary>Código del mensaje Conflict161.</summary>
            public const string Conflict161 = "BusinessErrors.Conflict161";

            /// <summary>Código del mensaje Conflict162.</summary>
            public const string Conflict162 = "BusinessErrors.Conflict162";

            /// <summary>Código del mensaje Conflict163.</summary>
            public const string Conflict163 = "BusinessErrors.Conflict163";

            /// <summary>Código del mensaje Conflict164.</summary>
            public const string Conflict164 = "BusinessErrors.Conflict164";

            /// <summary>Código del mensaje Conflict165.</summary>
            public const string Conflict165 = "BusinessErrors.Conflict165";

            /// <summary>Código del mensaje Conflict166.</summary>
            public const string Conflict166 = "BusinessErrors.Conflict166";

            /// <summary>Código del mensaje Conflict167.</summary>
            public const string Conflict167 = "BusinessErrors.Conflict167";

            /// <summary>Código del mensaje Conflict168.</summary>
            public const string Conflict168 = "BusinessErrors.Conflict168";

            /// <summary>Código del mensaje Conflict169.</summary>
            public const string Conflict169 = "BusinessErrors.Conflict169";

            /// <summary>Código del mensaje Conflict170.</summary>
            public const string Conflict170 = "BusinessErrors.Conflict170";

            /// <summary>Código del mensaje Conflict171.</summary>
            public const string Conflict171 = "BusinessErrors.Conflict171";

            /// <summary>Código del mensaje Conflict172.</summary>
            public const string Conflict172 = "BusinessErrors.Conflict172";

            /// <summary>Código del mensaje Conflict173.</summary>
            public const string Conflict173 = "BusinessErrors.Conflict173";

            /// <summary>Código del mensaje Conflict174.</summary>
            public const string Conflict174 = "BusinessErrors.Conflict174";

            /// <summary>Código del mensaje Conflict175.</summary>
            public const string Conflict175 = "BusinessErrors.Conflict175";

            /// <summary>Código del mensaje Conflict176.</summary>
            public const string Conflict176 = "BusinessErrors.Conflict176";

            /// <summary>Código del mensaje Conflict177.</summary>
            public const string Conflict177 = "BusinessErrors.Conflict177";

            /// <summary>Código del mensaje Forbidden001.</summary>
            public const string Forbidden001 = "BusinessErrors.Forbidden001";

            /// <summary>Código del mensaje Forbidden002.</summary>
            public const string Forbidden002 = "BusinessErrors.Forbidden002";

            /// <summary>Código del mensaje Forbidden003.</summary>
            public const string Forbidden003 = "BusinessErrors.Forbidden003";

            /// <summary>Código del mensaje Forbidden004.</summary>
            public const string Forbidden004 = "BusinessErrors.Forbidden004";

            /// <summary>Código del mensaje Forbidden005.</summary>
            public const string Forbidden005 = "BusinessErrors.Forbidden005";

            /// <summary>Código del mensaje Forbidden006.</summary>
            public const string Forbidden006 = "BusinessErrors.Forbidden006";

            /// <summary>Código del mensaje Forbidden007.</summary>
            public const string Forbidden007 = "BusinessErrors.Forbidden007";

            /// <summary>Código del mensaje Forbidden008.</summary>
            public const string Forbidden008 = "BusinessErrors.Forbidden008";

            /// <summary>Código del mensaje Forbidden009.</summary>
            public const string Forbidden009 = "BusinessErrors.Forbidden009";

            /// <summary>Código del mensaje Forbidden010.</summary>
            public const string Forbidden010 = "BusinessErrors.Forbidden010";

            /// <summary>Código del mensaje Forbidden011.</summary>
            public const string Forbidden011 = "BusinessErrors.Forbidden011";

            /// <summary>Código del mensaje Forbidden012.</summary>
            public const string Forbidden012 = "BusinessErrors.Forbidden012";

            /// <summary>Código del mensaje Forbidden013.</summary>
            public const string Forbidden013 = "BusinessErrors.Forbidden013";

            /// <summary>Código del mensaje Forbidden014.</summary>
            public const string Forbidden014 = "BusinessErrors.Forbidden014";

            /// <summary>Código del mensaje Forbidden015.</summary>
            public const string Forbidden015 = "BusinessErrors.Forbidden015";

            /// <summary>Código del mensaje Forbidden016.</summary>
            public const string Forbidden016 = "BusinessErrors.Forbidden016";

            /// <summary>Código del mensaje Forbidden017.</summary>
            public const string Forbidden017 = "BusinessErrors.Forbidden017";

            /// <summary>Código del mensaje Forbidden018.</summary>
            public const string Forbidden018 = "BusinessErrors.Forbidden018";

            /// <summary>Código del mensaje Forbidden019.</summary>
            public const string Forbidden019 = "BusinessErrors.Forbidden019";

            /// <summary>Código del mensaje Forbidden020.</summary>
            public const string Forbidden020 = "BusinessErrors.Forbidden020";

            /// <summary>Código del mensaje Forbidden021.</summary>
            public const string Forbidden021 = "BusinessErrors.Forbidden021";

            /// <summary>Código del mensaje Forbidden022.</summary>
            public const string Forbidden022 = "BusinessErrors.Forbidden022";

            /// <summary>Código del mensaje Forbidden023.</summary>
            public const string Forbidden023 = "BusinessErrors.Forbidden023";

            /// <summary>Código del mensaje Forbidden024.</summary>
            public const string Forbidden024 = "BusinessErrors.Forbidden024";

            /// <summary>Código del mensaje Forbidden025.</summary>
            public const string Forbidden025 = "BusinessErrors.Forbidden025";

            /// <summary>Código del mensaje Forbidden026.</summary>
            public const string Forbidden026 = "BusinessErrors.Forbidden026";

            /// <summary>Código del mensaje Forbidden027.</summary>
            public const string Forbidden027 = "BusinessErrors.Forbidden027";

            /// <summary>Código del mensaje Forbidden028.</summary>
            public const string Forbidden028 = "BusinessErrors.Forbidden028";

            /// <summary>Código del mensaje Forbidden029.</summary>
            public const string Forbidden029 = "BusinessErrors.Forbidden029";

            /// <summary>Código del mensaje Forbidden030.</summary>
            public const string Forbidden030 = "BusinessErrors.Forbidden030";

            /// <summary>Código del mensaje Forbidden031.</summary>
            public const string Forbidden031 = "BusinessErrors.Forbidden031";

            /// <summary>Código del mensaje Forbidden032.</summary>
            public const string Forbidden032 = "BusinessErrors.Forbidden032";

            /// <summary>Código del mensaje Forbidden033.</summary>
            public const string Forbidden033 = "BusinessErrors.Forbidden033";

            /// <summary>Código del mensaje Forbidden034.</summary>
            public const string Forbidden034 = "BusinessErrors.Forbidden034";

            /// <summary>Código del mensaje Forbidden035.</summary>
            public const string Forbidden035 = "BusinessErrors.Forbidden035";

            /// <summary>Código del mensaje Forbidden036.</summary>
            public const string Forbidden036 = "BusinessErrors.Forbidden036";

            /// <summary>Código del mensaje Forbidden037.</summary>
            public const string Forbidden037 = "BusinessErrors.Forbidden037";

            /// <summary>Código del mensaje Forbidden038.</summary>
            public const string Forbidden038 = "BusinessErrors.Forbidden038";

            /// <summary>Código del mensaje Forbidden039.</summary>
            public const string Forbidden039 = "BusinessErrors.Forbidden039";

            /// <summary>Código del mensaje Forbidden040.</summary>
            public const string Forbidden040 = "BusinessErrors.Forbidden040";

            /// <summary>Código del mensaje Forbidden041.</summary>
            public const string Forbidden041 = "BusinessErrors.Forbidden041";

            /// <summary>Código del mensaje Forbidden042.</summary>
            public const string Forbidden042 = "BusinessErrors.Forbidden042";

            /// <summary>Código del mensaje Forbidden043.</summary>
            public const string Forbidden043 = "BusinessErrors.Forbidden043";

            /// <summary>Código del mensaje Forbidden044.</summary>
            public const string Forbidden044 = "BusinessErrors.Forbidden044";

            /// <summary>Código del mensaje Forbidden045.</summary>
            public const string Forbidden045 = "BusinessErrors.Forbidden045";

            /// <summary>Código del mensaje Forbidden046.</summary>
            public const string Forbidden046 = "BusinessErrors.Forbidden046";

            /// <summary>Código del mensaje Forbidden047.</summary>
            public const string Forbidden047 = "BusinessErrors.Forbidden047";

            /// <summary>Código del mensaje Forbidden048.</summary>
            public const string Forbidden048 = "BusinessErrors.Forbidden048";

            /// <summary>Código del mensaje Forbidden049.</summary>
            public const string Forbidden049 = "BusinessErrors.Forbidden049";

            /// <summary>Código del mensaje Forbidden050.</summary>
            public const string Forbidden050 = "BusinessErrors.Forbidden050";

            /// <summary>Código del mensaje Forbidden051.</summary>
            public const string Forbidden051 = "BusinessErrors.Forbidden051";

            /// <summary>Código del mensaje Forbidden052.</summary>
            public const string Forbidden052 = "BusinessErrors.Forbidden052";

            /// <summary>Código del mensaje Forbidden053.</summary>
            public const string Forbidden053 = "BusinessErrors.Forbidden053";

            /// <summary>Código del mensaje Forbidden054.</summary>
            public const string Forbidden054 = "BusinessErrors.Forbidden054";

            /// <summary>Código del mensaje Forbidden055.</summary>
            public const string Forbidden055 = "BusinessErrors.Forbidden055";

            /// <summary>Código del mensaje Forbidden056.</summary>
            public const string Forbidden056 = "BusinessErrors.Forbidden056";

            /// <summary>Código del mensaje Forbidden057.</summary>
            public const string Forbidden057 = "BusinessErrors.Forbidden057";

            /// <summary>Código del mensaje Forbidden058.</summary>
            public const string Forbidden058 = "BusinessErrors.Forbidden058";

            /// <summary>Código del mensaje Forbidden059.</summary>
            public const string Forbidden059 = "BusinessErrors.Forbidden059";

            /// <summary>Código del mensaje NotFound001.</summary>
            public const string NotFound001 = "BusinessErrors.NotFound001";

            /// <summary>Código del mensaje NotFound002.</summary>
            public const string NotFound002 = "BusinessErrors.NotFound002";

            /// <summary>Código del mensaje NotFound003.</summary>
            public const string NotFound003 = "BusinessErrors.NotFound003";

            /// <summary>Código del mensaje NotFound004.</summary>
            public const string NotFound004 = "BusinessErrors.NotFound004";

            /// <summary>Código del mensaje NotFound005.</summary>
            public const string NotFound005 = "BusinessErrors.NotFound005";

            /// <summary>Código del mensaje NotFound006.</summary>
            public const string NotFound006 = "BusinessErrors.NotFound006";

            /// <summary>Código del mensaje NotFound007.</summary>
            public const string NotFound007 = "BusinessErrors.NotFound007";

            /// <summary>Código del mensaje NotFound008.</summary>
            public const string NotFound008 = "BusinessErrors.NotFound008";

            /// <summary>Código del mensaje NotFound009.</summary>
            public const string NotFound009 = "BusinessErrors.NotFound009";

            /// <summary>Código del mensaje NotFound010.</summary>
            public const string NotFound010 = "BusinessErrors.NotFound010";

            /// <summary>Código del mensaje NotFound011.</summary>
            public const string NotFound011 = "BusinessErrors.NotFound011";

            /// <summary>Código del mensaje NotFound012.</summary>
            public const string NotFound012 = "BusinessErrors.NotFound012";

            /// <summary>Código del mensaje NotFound013.</summary>
            public const string NotFound013 = "BusinessErrors.NotFound013";

            /// <summary>Código del mensaje NotFound014.</summary>
            public const string NotFound014 = "BusinessErrors.NotFound014";

            /// <summary>Código del mensaje NotFound015.</summary>
            public const string NotFound015 = "BusinessErrors.NotFound015";

            /// <summary>Código del mensaje NotFound016.</summary>
            public const string NotFound016 = "BusinessErrors.NotFound016";

            /// <summary>Código del mensaje NotFound017.</summary>
            public const string NotFound017 = "BusinessErrors.NotFound017";

            /// <summary>Código del mensaje NotFound018.</summary>
            public const string NotFound018 = "BusinessErrors.NotFound018";

            /// <summary>Código del mensaje NotFound019.</summary>
            public const string NotFound019 = "BusinessErrors.NotFound019";

            /// <summary>Código del mensaje NotFound020.</summary>
            public const string NotFound020 = "BusinessErrors.NotFound020";

            /// <summary>Código del mensaje NotFound021.</summary>
            public const string NotFound021 = "BusinessErrors.NotFound021";

            /// <summary>Código del mensaje NotFound022.</summary>
            public const string NotFound022 = "BusinessErrors.NotFound022";

            /// <summary>Código del mensaje NotFound023.</summary>
            public const string NotFound023 = "BusinessErrors.NotFound023";

            /// <summary>Código del mensaje NotFound024.</summary>
            public const string NotFound024 = "BusinessErrors.NotFound024";

            /// <summary>Código del mensaje NotFound025.</summary>
            public const string NotFound025 = "BusinessErrors.NotFound025";

            /// <summary>Código del mensaje NotFound026.</summary>
            public const string NotFound026 = "BusinessErrors.NotFound026";

            /// <summary>Código del mensaje NotFound027.</summary>
            public const string NotFound027 = "BusinessErrors.NotFound027";

            /// <summary>Código del mensaje NotFound028.</summary>
            public const string NotFound028 = "BusinessErrors.NotFound028";

            /// <summary>Código del mensaje NotFound029.</summary>
            public const string NotFound029 = "BusinessErrors.NotFound029";

            /// <summary>Código del mensaje NotFound030.</summary>
            public const string NotFound030 = "BusinessErrors.NotFound030";

            /// <summary>Código del mensaje NotFound031.</summary>
            public const string NotFound031 = "BusinessErrors.NotFound031";

            /// <summary>Código del mensaje NotFound032.</summary>
            public const string NotFound032 = "BusinessErrors.NotFound032";

            /// <summary>Código del mensaje NotFound033.</summary>
            public const string NotFound033 = "BusinessErrors.NotFound033";

            /// <summary>Código del mensaje NotFound034.</summary>
            public const string NotFound034 = "BusinessErrors.NotFound034";

            /// <summary>Código del mensaje NotFound035.</summary>
            public const string NotFound035 = "BusinessErrors.NotFound035";

            /// <summary>Código del mensaje NotFound036.</summary>
            public const string NotFound036 = "BusinessErrors.NotFound036";

            /// <summary>Código del mensaje NotFound037.</summary>
            public const string NotFound037 = "BusinessErrors.NotFound037";

            /// <summary>Código del mensaje NotFound038.</summary>
            public const string NotFound038 = "BusinessErrors.NotFound038";

            /// <summary>Código del mensaje NotFound039.</summary>
            public const string NotFound039 = "BusinessErrors.NotFound039";

            /// <summary>Código del mensaje NotFound040.</summary>
            public const string NotFound040 = "BusinessErrors.NotFound040";

            /// <summary>Código del mensaje Validation001.</summary>
            public const string Validation001 = "BusinessErrors.Validation001";

            /// <summary>Código del mensaje Validation002.</summary>
            public const string Validation002 = "BusinessErrors.Validation002";

            /// <summary>Código del mensaje Validation003.</summary>
            public const string Validation003 = "BusinessErrors.Validation003";

            /// <summary>Código del mensaje Validation004.</summary>
            public const string Validation004 = "BusinessErrors.Validation004";

            /// <summary>Código del mensaje Validation005.</summary>
            public const string Validation005 = "BusinessErrors.Validation005";

            /// <summary>Código del mensaje Validation006.</summary>
            public const string Validation006 = "BusinessErrors.Validation006";

            /// <summary>Código del mensaje Validation007.</summary>
            public const string Validation007 = "BusinessErrors.Validation007";

            /// <summary>Código del mensaje Validation008.</summary>
            public const string Validation008 = "BusinessErrors.Validation008";

            /// <summary>Código del mensaje Validation009.</summary>
            public const string Validation009 = "BusinessErrors.Validation009";

            /// <summary>Código del mensaje Validation010.</summary>
            public const string Validation010 = "BusinessErrors.Validation010";

            /// <summary>Código del mensaje Validation011.</summary>
            public const string Validation011 = "BusinessErrors.Validation011";

            /// <summary>Código del mensaje Validation012.</summary>
            public const string Validation012 = "BusinessErrors.Validation012";

            /// <summary>Código del mensaje Validation013.</summary>
            public const string Validation013 = "BusinessErrors.Validation013";

            /// <summary>Código del mensaje Validation014.</summary>
            public const string Validation014 = "BusinessErrors.Validation014";

            /// <summary>Código del mensaje Validation015.</summary>
            public const string Validation015 = "BusinessErrors.Validation015";

            /// <summary>Código del mensaje Validation016.</summary>
            public const string Validation016 = "BusinessErrors.Validation016";

            /// <summary>Código del mensaje Validation017.</summary>
            public const string Validation017 = "BusinessErrors.Validation017";

            /// <summary>Código del mensaje Validation018.</summary>
            public const string Validation018 = "BusinessErrors.Validation018";

            /// <summary>Código del mensaje Validation019.</summary>
            public const string Validation019 = "BusinessErrors.Validation019";

            /// <summary>Código del mensaje Validation020.</summary>
            public const string Validation020 = "BusinessErrors.Validation020";

            /// <summary>Código del mensaje Validation021.</summary>
            public const string Validation021 = "BusinessErrors.Validation021";

            /// <summary>Código del mensaje Validation022.</summary>
            public const string Validation022 = "BusinessErrors.Validation022";

            /// <summary>Código del mensaje Validation023.</summary>
            public const string Validation023 = "BusinessErrors.Validation023";

            /// <summary>Código del mensaje Validation024.</summary>
            public const string Validation024 = "BusinessErrors.Validation024";

            /// <summary>Código del mensaje Validation025.</summary>
            public const string Validation025 = "BusinessErrors.Validation025";

            /// <summary>Código del mensaje Validation026.</summary>
            public const string Validation026 = "BusinessErrors.Validation026";

            /// <summary>Código del mensaje Validation027.</summary>
            public const string Validation027 = "BusinessErrors.Validation027";

            /// <summary>Código del mensaje Validation028.</summary>
            public const string Validation028 = "BusinessErrors.Validation028";

            /// <summary>Código del mensaje Validation029.</summary>
            public const string Validation029 = "BusinessErrors.Validation029";

            /// <summary>Código del mensaje Validation030.</summary>
            public const string Validation030 = "BusinessErrors.Validation030";

            /// <summary>Código del mensaje Validation031.</summary>
            public const string Validation031 = "BusinessErrors.Validation031";

            /// <summary>Código del mensaje Validation032.</summary>
            public const string Validation032 = "BusinessErrors.Validation032";

            /// <summary>Código del mensaje Validation033.</summary>
            public const string Validation033 = "BusinessErrors.Validation033";

            /// <summary>Código del mensaje Validation034.</summary>
            public const string Validation034 = "BusinessErrors.Validation034";

            /// <summary>Código del mensaje Validation035.</summary>
            public const string Validation035 = "BusinessErrors.Validation035";

            /// <summary>Código del mensaje Validation036.</summary>
            public const string Validation036 = "BusinessErrors.Validation036";

            /// <summary>Código del mensaje Validation037.</summary>
            public const string Validation037 = "BusinessErrors.Validation037";

            /// <summary>Código del mensaje Validation038.</summary>
            public const string Validation038 = "BusinessErrors.Validation038";

            /// <summary>Código del mensaje Validation039.</summary>
            public const string Validation039 = "BusinessErrors.Validation039";

            /// <summary>Código del mensaje Validation040.</summary>
            public const string Validation040 = "BusinessErrors.Validation040";

            /// <summary>Código del mensaje Validation041.</summary>
            public const string Validation041 = "BusinessErrors.Validation041";

            /// <summary>Código del mensaje Validation042.</summary>
            public const string Validation042 = "BusinessErrors.Validation042";

            /// <summary>Código del mensaje Validation043.</summary>
            public const string Validation043 = "BusinessErrors.Validation043";

            /// <summary>Código del mensaje Validation044.</summary>
            public const string Validation044 = "BusinessErrors.Validation044";

            /// <summary>Código del mensaje Validation045.</summary>
            public const string Validation045 = "BusinessErrors.Validation045";

            /// <summary>Código del mensaje Validation046.</summary>
            public const string Validation046 = "BusinessErrors.Validation046";

            /// <summary>Código del mensaje Validation047.</summary>
            public const string Validation047 = "BusinessErrors.Validation047";

            /// <summary>Código del mensaje Validation048.</summary>
            public const string Validation048 = "BusinessErrors.Validation048";

            /// <summary>Código del mensaje Validation049.</summary>
            public const string Validation049 = "BusinessErrors.Validation049";

            /// <summary>Código del mensaje Validation050.</summary>
            public const string Validation050 = "BusinessErrors.Validation050";

            /// <summary>Código del mensaje Validation051.</summary>
            public const string Validation051 = "BusinessErrors.Validation051";

            /// <summary>Código del mensaje Validation052.</summary>
            public const string Validation052 = "BusinessErrors.Validation052";

            /// <summary>Código del mensaje Validation053.</summary>
            public const string Validation053 = "BusinessErrors.Validation053";

            /// <summary>Código del mensaje Validation054.</summary>
            public const string Validation054 = "BusinessErrors.Validation054";

            /// <summary>Código del mensaje Validation055.</summary>
            public const string Validation055 = "BusinessErrors.Validation055";

            /// <summary>Código del mensaje Validation056.</summary>
            public const string Validation056 = "BusinessErrors.Validation056";

            /// <summary>Código del mensaje Validation057.</summary>
            public const string Validation057 = "BusinessErrors.Validation057";

            /// <summary>Código del mensaje Validation058.</summary>
            public const string Validation058 = "BusinessErrors.Validation058";

            /// <summary>Código del mensaje Validation059.</summary>
            public const string Validation059 = "BusinessErrors.Validation059";

            /// <summary>Código del mensaje Validation060.</summary>
            public const string Validation060 = "BusinessErrors.Validation060";

            /// <summary>Código del mensaje Validation061.</summary>
            public const string Validation061 = "BusinessErrors.Validation061";

            /// <summary>Código del mensaje Validation062.</summary>
            public const string Validation062 = "BusinessErrors.Validation062";

            /// <summary>Código del mensaje Validation063.</summary>
            public const string Validation063 = "BusinessErrors.Validation063";

            /// <summary>Código del mensaje Validation064.</summary>
            public const string Validation064 = "BusinessErrors.Validation064";

            /// <summary>Código del mensaje Validation065.</summary>
            public const string Validation065 = "BusinessErrors.Validation065";

            /// <summary>Código del mensaje Validation066.</summary>
            public const string Validation066 = "BusinessErrors.Validation066";

            /// <summary>Código del mensaje Validation067.</summary>
            public const string Validation067 = "BusinessErrors.Validation067";

            /// <summary>Código del mensaje Validation068.</summary>
            public const string Validation068 = "BusinessErrors.Validation068";

            /// <summary>Código del mensaje Validation069.</summary>
            public const string Validation069 = "BusinessErrors.Validation069";

            /// <summary>Código del mensaje Validation070.</summary>
            public const string Validation070 = "BusinessErrors.Validation070";

            /// <summary>Código del mensaje Validation071.</summary>
            public const string Validation071 = "BusinessErrors.Validation071";

            /// <summary>Código del mensaje Validation072.</summary>
            public const string Validation072 = "BusinessErrors.Validation072";

            /// <summary>Código del mensaje Validation073.</summary>
            public const string Validation073 = "BusinessErrors.Validation073";

            /// <summary>Código del mensaje Validation074.</summary>
            public const string Validation074 = "BusinessErrors.Validation074";

            /// <summary>Código del mensaje Validation075.</summary>
            public const string Validation075 = "BusinessErrors.Validation075";

            /// <summary>Código del mensaje Validation076.</summary>
            public const string Validation076 = "BusinessErrors.Validation076";

            /// <summary>Código del mensaje Validation077.</summary>
            public const string Validation077 = "BusinessErrors.Validation077";

            /// <summary>Código del mensaje Validation078.</summary>
            public const string Validation078 = "BusinessErrors.Validation078";

            /// <summary>Código del mensaje Validation079.</summary>
            public const string Validation079 = "BusinessErrors.Validation079";

            /// <summary>Código del mensaje Validation080.</summary>
            public const string Validation080 = "BusinessErrors.Validation080";

            /// <summary>Código del mensaje Validation081.</summary>
            public const string Validation081 = "BusinessErrors.Validation081";

            /// <summary>Código del mensaje Validation082.</summary>
            public const string Validation082 = "BusinessErrors.Validation082";

            /// <summary>Código del mensaje Validation083.</summary>
            public const string Validation083 = "BusinessErrors.Validation083";

            /// <summary>Código del mensaje Validation084.</summary>
            public const string Validation084 = "BusinessErrors.Validation084";

            /// <summary>Código del mensaje Validation085.</summary>
            public const string Validation085 = "BusinessErrors.Validation085";

            /// <summary>Código del mensaje Validation086.</summary>
            public const string Validation086 = "BusinessErrors.Validation086";

            /// <summary>Código del mensaje Validation087.</summary>
            public const string Validation087 = "BusinessErrors.Validation087";

            /// <summary>Código del mensaje Validation088.</summary>
            public const string Validation088 = "BusinessErrors.Validation088";

            /// <summary>Código del mensaje Validation089.</summary>
            public const string Validation089 = "BusinessErrors.Validation089";

            /// <summary>Código del mensaje Validation090.</summary>
            public const string Validation090 = "BusinessErrors.Validation090";

            /// <summary>Código del mensaje Validation091.</summary>
            public const string Validation091 = "BusinessErrors.Validation091";

            /// <summary>Código del mensaje Validation092.</summary>
            public const string Validation092 = "BusinessErrors.Validation092";

            /// <summary>Código del mensaje Validation093.</summary>
            public const string Validation093 = "BusinessErrors.Validation093";

            /// <summary>Código del mensaje Validation094.</summary>
            public const string Validation094 = "BusinessErrors.Validation094";

            /// <summary>Código del mensaje Validation095.</summary>
            public const string Validation095 = "BusinessErrors.Validation095";

            /// <summary>Código del mensaje Validation096.</summary>
            public const string Validation096 = "BusinessErrors.Validation096";

            /// <summary>Código del mensaje Validation097.</summary>
            public const string Validation097 = "BusinessErrors.Validation097";

            /// <summary>Código del mensaje Validation098.</summary>
            public const string Validation098 = "BusinessErrors.Validation098";

            /// <summary>Código del mensaje Validation099.</summary>
            public const string Validation099 = "BusinessErrors.Validation099";

            /// <summary>Código del mensaje Validation100.</summary>
            public const string Validation100 = "BusinessErrors.Validation100";

            /// <summary>Código del mensaje Validation101.</summary>
            public const string Validation101 = "BusinessErrors.Validation101";

            /// <summary>Código del mensaje Validation102.</summary>
            public const string Validation102 = "BusinessErrors.Validation102";

            /// <summary>Código del mensaje Validation103.</summary>
            public const string Validation103 = "BusinessErrors.Validation103";

            /// <summary>Código del mensaje Validation104.</summary>
            public const string Validation104 = "BusinessErrors.Validation104";

            /// <summary>Código del mensaje Validation105.</summary>
            public const string Validation105 = "BusinessErrors.Validation105";

            /// <summary>Código del mensaje Validation106.</summary>
            public const string Validation106 = "BusinessErrors.Validation106";

            /// <summary>Código del mensaje Validation107.</summary>
            public const string Validation107 = "BusinessErrors.Validation107";

            /// <summary>Código del mensaje Validation108.</summary>
            public const string Validation108 = "BusinessErrors.Validation108";

            /// <summary>Código del mensaje Validation109.</summary>
            public const string Validation109 = "BusinessErrors.Validation109";

            /// <summary>Código del mensaje Validation110.</summary>
            public const string Validation110 = "BusinessErrors.Validation110";

            /// <summary>Código del mensaje Validation111.</summary>
            public const string Validation111 = "BusinessErrors.Validation111";

            /// <summary>Código del mensaje Validation112.</summary>
            public const string Validation112 = "BusinessErrors.Validation112";

            /// <summary>Código del mensaje Validation113.</summary>
            public const string Validation113 = "BusinessErrors.Validation113";

            /// <summary>Código del mensaje Validation114.</summary>
            public const string Validation114 = "BusinessErrors.Validation114";

            /// <summary>Código del mensaje Validation115.</summary>
            public const string Validation115 = "BusinessErrors.Validation115";

            /// <summary>Código del mensaje Validation116.</summary>
            public const string Validation116 = "BusinessErrors.Validation116";

            /// <summary>Código del mensaje Validation117.</summary>
            public const string Validation117 = "BusinessErrors.Validation117";

            /// <summary>Código del mensaje Validation118.</summary>
            public const string Validation118 = "BusinessErrors.Validation118";

            /// <summary>Código del mensaje Validation119.</summary>
            public const string Validation119 = "BusinessErrors.Validation119";

            /// <summary>Código del mensaje Validation120.</summary>
            public const string Validation120 = "BusinessErrors.Validation120";

            /// <summary>Código del mensaje Validation121.</summary>
            public const string Validation121 = "BusinessErrors.Validation121";

            /// <summary>Código del mensaje Validation122.</summary>
            public const string Validation122 = "BusinessErrors.Validation122";

            /// <summary>Código del mensaje Validation123.</summary>
            public const string Validation123 = "BusinessErrors.Validation123";

            /// <summary>Código del mensaje Validation124.</summary>
            public const string Validation124 = "BusinessErrors.Validation124";

            /// <summary>Código del mensaje Validation125.</summary>
            public const string Validation125 = "BusinessErrors.Validation125";

            /// <summary>Código del mensaje Validation126.</summary>
            public const string Validation126 = "BusinessErrors.Validation126";

            /// <summary>Código del mensaje Validation127.</summary>
            public const string Validation127 = "BusinessErrors.Validation127";

            /// <summary>Código del mensaje Validation128.</summary>
            public const string Validation128 = "BusinessErrors.Validation128";

            /// <summary>Código del mensaje Validation129.</summary>
            public const string Validation129 = "BusinessErrors.Validation129";

            /// <summary>Código del mensaje Validation130.</summary>
            public const string Validation130 = "BusinessErrors.Validation130";

            /// <summary>Código del mensaje Validation131.</summary>
            public const string Validation131 = "BusinessErrors.Validation131";

            /// <summary>Código del mensaje Validation132.</summary>
            public const string Validation132 = "BusinessErrors.Validation132";

            /// <summary>Código del mensaje Validation133.</summary>
            public const string Validation133 = "BusinessErrors.Validation133";

            /// <summary>Código del mensaje Validation134.</summary>
            public const string Validation134 = "BusinessErrors.Validation134";

            /// <summary>Código del mensaje Validation135.</summary>
            public const string Validation135 = "BusinessErrors.Validation135";

            /// <summary>Código del mensaje Validation136.</summary>
            public const string Validation136 = "BusinessErrors.Validation136";

            /// <summary>Código del mensaje Validation137.</summary>
            public const string Validation137 = "BusinessErrors.Validation137";

            /// <summary>Código del mensaje Validation138.</summary>
            public const string Validation138 = "BusinessErrors.Validation138";

        }

        /// <summary>Códigos de la categoría CompanyValidation.</summary>
        public static class CompanyValidation
        {
            /// <summary>Código del mensaje InvalidRucChecksum.</summary>
            public const string InvalidRucChecksum = "CompanyValidation.InvalidRucChecksum";

            /// <summary>Código del mensaje InvalidRucLength.</summary>
            public const string InvalidRucLength = "CompanyValidation.InvalidRucLength";

            /// <summary>Código del mensaje UnregisteredUserNamesRequired.</summary>
            public const string UnregisteredUserNamesRequired = "CompanyValidation.UnregisteredUserNamesRequired";

        }

        /// <summary>Códigos de la categoría Customer.</summary>
        public static class Customer
        {
            /// <summary>Código del mensaje BusinessNameRequired.</summary>
            public const string BusinessNameRequired = "Customer.BusinessNameRequired";

            /// <summary>Código del mensaje ChooseDocumentType.</summary>
            public const string ChooseDocumentType = "Customer.ChooseDocumentType";

            /// <summary>Código del mensaje DocumentExists.</summary>
            public const string DocumentExists = "Customer.DocumentExists";

            /// <summary>Código del mensaje DocumentNotFound.</summary>
            public const string DocumentNotFound = "Customer.DocumentNotFound";

            /// <summary>Código del mensaje FullNameRequired.</summary>
            public const string FullNameRequired = "Customer.FullNameRequired";

            /// <summary>Código del mensaje Inactive.</summary>
            public const string Inactive = "Customer.Inactive";

            /// <summary>Código del mensaje InvalidEmail.</summary>
            public const string InvalidEmail = "Customer.InvalidEmail";

            /// <summary>Código del mensaje InvalidPhone.</summary>
            public const string InvalidPhone = "Customer.InvalidPhone";

            /// <summary>Código del mensaje Maximum200Characters.</summary>
            public const string Maximum200Characters = "Customer.Maximum200Characters";

            /// <summary>Código del mensaje Maximum250Characters.</summary>
            public const string Maximum250Characters = "Customer.Maximum250Characters";

            /// <summary>Código del mensaje NotFound.</summary>
            public const string NotFound = "Customer.NotFound";

            /// <summary>Código del mensaje OtherDocumentExists.</summary>
            public const string OtherDocumentExists = "Customer.OtherDocumentExists";

        }

        /// <summary>Códigos de la categoría DashboardAlerts.</summary>
        public static class DashboardAlerts
        {
            /// <summary>Código de la alerta Rejected.</summary>
            public const string Rejected = "DashboardAlerts.Rejected";

            /// <summary>Código de la alerta Pending.</summary>
            public const string Pending = "DashboardAlerts.Pending";

            /// <summary>Código de la alerta CertificateExpires.</summary>
            public const string CertificateExpires = "DashboardAlerts.CertificateExpires";


            /// <summary>Código del mensaje CertificateTitle.</summary>
            public const string CertificateTitle = "DashboardAlerts.CertificateTitle";

            /// <summary>Código del mensaje PendingTitle.</summary>
            public const string PendingTitle = "DashboardAlerts.PendingTitle";

            /// <summary>Código del mensaje RejectedTitle.</summary>
            public const string RejectedTitle = "DashboardAlerts.RejectedTitle";

        }

        /// <summary>Códigos de la categoría DomainTemplates.</summary>
        public static class DomainTemplates
        {
            /// <summary>Código de la etiqueta de ítem.</summary>
            public const string ItemLabel = "DomainTemplates.ItemLabel";

            /// <summary>Plantilla FreeItemValue.</summary>
            public const string FreeItemValue = "DomainTemplates.FreeItemValue";

            /// <summary>Plantilla PositiveItemValue.</summary>
            public const string PositiveItemValue = "DomainTemplates.PositiveItemValue";

            /// <summary>Plantilla InstallmentsAboveTotal.</summary>
            public const string InstallmentsAboveTotal = "DomainTemplates.InstallmentsAboveTotal";

            /// <summary>Plantilla InstallmentsAboveNet.</summary>
            public const string InstallmentsAboveNet = "DomainTemplates.InstallmentsAboveNet";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "DomainTemplates.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "DomainTemplates.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "DomainTemplates.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "DomainTemplates.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "DomainTemplates.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "DomainTemplates.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "DomainTemplates.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "DomainTemplates.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "DomainTemplates.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "DomainTemplates.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "DomainTemplates.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "DomainTemplates.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "DomainTemplates.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "DomainTemplates.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "DomainTemplates.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "DomainTemplates.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "DomainTemplates.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "DomainTemplates.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "DomainTemplates.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "DomainTemplates.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "DomainTemplates.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "DomainTemplates.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "DomainTemplates.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "DomainTemplates.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "DomainTemplates.Message025";

            /// <summary>Código del mensaje Message026.</summary>
            public const string Message026 = "DomainTemplates.Message026";

        }

        /// <summary>Códigos de la categoría DomainValidation.</summary>
        public static class DomainValidation
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "DomainValidation.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "DomainValidation.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "DomainValidation.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "DomainValidation.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "DomainValidation.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "DomainValidation.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "DomainValidation.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "DomainValidation.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "DomainValidation.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "DomainValidation.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "DomainValidation.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "DomainValidation.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "DomainValidation.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "DomainValidation.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "DomainValidation.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "DomainValidation.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "DomainValidation.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "DomainValidation.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "DomainValidation.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "DomainValidation.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "DomainValidation.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "DomainValidation.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "DomainValidation.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "DomainValidation.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "DomainValidation.Message025";

            /// <summary>Código del mensaje Message026.</summary>
            public const string Message026 = "DomainValidation.Message026";

            /// <summary>Código del mensaje Message027.</summary>
            public const string Message027 = "DomainValidation.Message027";

            /// <summary>Código del mensaje Message028.</summary>
            public const string Message028 = "DomainValidation.Message028";

            /// <summary>Código del mensaje Message029.</summary>
            public const string Message029 = "DomainValidation.Message029";

            /// <summary>Código del mensaje Message030.</summary>
            public const string Message030 = "DomainValidation.Message030";

            /// <summary>Código del mensaje Message031.</summary>
            public const string Message031 = "DomainValidation.Message031";

            /// <summary>Código del mensaje Message032.</summary>
            public const string Message032 = "DomainValidation.Message032";

            /// <summary>Código del mensaje Message033.</summary>
            public const string Message033 = "DomainValidation.Message033";

            /// <summary>Código del mensaje Message034.</summary>
            public const string Message034 = "DomainValidation.Message034";

            /// <summary>Código del mensaje Message035.</summary>
            public const string Message035 = "DomainValidation.Message035";

            /// <summary>Código del mensaje Message036.</summary>
            public const string Message036 = "DomainValidation.Message036";

            /// <summary>Código del mensaje Message037.</summary>
            public const string Message037 = "DomainValidation.Message037";

            /// <summary>Código del mensaje Message038.</summary>
            public const string Message038 = "DomainValidation.Message038";

            /// <summary>Código del mensaje Message039.</summary>
            public const string Message039 = "DomainValidation.Message039";

            /// <summary>Código del mensaje Message040.</summary>
            public const string Message040 = "DomainValidation.Message040";

            /// <summary>Código del mensaje Message041.</summary>
            public const string Message041 = "DomainValidation.Message041";

            /// <summary>Código del mensaje Message042.</summary>
            public const string Message042 = "DomainValidation.Message042";

            /// <summary>Código del mensaje Message043.</summary>
            public const string Message043 = "DomainValidation.Message043";

            /// <summary>Código del mensaje Message044.</summary>
            public const string Message044 = "DomainValidation.Message044";

            /// <summary>Código del mensaje Message045.</summary>
            public const string Message045 = "DomainValidation.Message045";

            /// <summary>Código del mensaje Message046.</summary>
            public const string Message046 = "DomainValidation.Message046";

            /// <summary>Código del mensaje Message047.</summary>
            public const string Message047 = "DomainValidation.Message047";

            /// <summary>Código del mensaje Message048.</summary>
            public const string Message048 = "DomainValidation.Message048";

            /// <summary>Código del mensaje Message049.</summary>
            public const string Message049 = "DomainValidation.Message049";

            /// <summary>Código del mensaje Message050.</summary>
            public const string Message050 = "DomainValidation.Message050";

        }

        /// <summary>Códigos de la categoría Error.</summary>
        public static class Error
        {
            /// <summary>Código de ruta inexistente.</summary>
            public const string RouteNotFound = "Error.RouteNotFound";

            /// <summary>Código de método no permitido.</summary>
            public const string MethodNotAllowed = "Error.MethodNotAllowed";

            /// <summary>El valor recibido no puede convertirse o no cumple el formato esperado.</summary>
            public const string InvalidFieldValue = "Error.InvalidFieldValue";

            /// <summary>Código del mensaje ApiRequestLimit.</summary>
            public const string ApiRequestLimit = "Error.ApiRequestLimit";

            /// <summary>Código del mensaje ChangeTemporaryCredential.</summary>
            public const string ChangeTemporaryCredential = "Error.ChangeTemporaryCredential";

            /// <summary>Código del mensaje CompanyChanged.</summary>
            public const string CompanyChanged = "Error.CompanyChanged";

            /// <summary>Código del mensaje CompanyRequired.</summary>
            public const string CompanyRequired = "Error.CompanyRequired";

            /// <summary>Código del mensaje FormTooLarge.</summary>
            public const string FormTooLarge = "Error.FormTooLarge";

            /// <summary>Código del mensaje InvalidData.</summary>
            public const string InvalidData = "Error.InvalidData";

            /// <summary>Código del mensaje Operation.</summary>
            public const string Operation = "Error.Operation";

            /// <summary>Código del mensaje PlatformPermissionDenied.</summary>
            public const string PlatformPermissionDenied = "Error.PlatformPermissionDenied";

            /// <summary>Código del mensaje RequestTooLarge.</summary>
            public const string RequestTooLarge = "Error.RequestTooLarge";

            /// <summary>Código del mensaje SearchTextTooShort.</summary>
            public const string SearchTextTooShort = "Error.SearchTextTooShort";

            /// <summary>Código del mensaje TooManyAttempts.</summary>
            public const string TooManyAttempts = "Error.TooManyAttempts";

            /// <summary>Código del mensaje TransferUnavailable.</summary>
            public const string TransferUnavailable = "Error.TransferUnavailable";

            /// <summary>Código del mensaje UnexpectedError.</summary>
            public const string UnexpectedError = "Error.UnexpectedError";

            /// <summary>Código del mensaje UploadLimitUnavailable.</summary>
            public const string UploadLimitUnavailable = "Error.UploadLimitUnavailable";

            /// <summary>Código del mensaje VerificationExpired.</summary>
            public const string VerificationExpired = "Error.VerificationExpired";

        }

        /// <summary>Códigos de la categoría GuideTemplates.</summary>
        public static class GuideTemplates
        {
            /// <summary>Mensaje PartyName.</summary>
            public const string PartyName = "GuideTemplates.PartyName";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "GuideTemplates.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "GuideTemplates.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "GuideTemplates.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "GuideTemplates.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "GuideTemplates.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "GuideTemplates.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "GuideTemplates.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "GuideTemplates.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "GuideTemplates.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "GuideTemplates.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "GuideTemplates.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "GuideTemplates.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "GuideTemplates.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "GuideTemplates.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "GuideTemplates.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "GuideTemplates.Message016";

        }

        /// <summary>Códigos de la categoría GuideValidation.</summary>
        public static class GuideValidation
        {
            /// <summary>Mensaje MotiveDescription.</summary>
            public const string MotiveDescription = "GuideValidation.MotiveDescription";

            /// <summary>Mensaje CarrierName.</summary>
            public const string CarrierName = "GuideValidation.CarrierName";

            /// <summary>Mensaje DriverFirstNames.</summary>
            public const string DriverFirstNames = "GuideValidation.DriverFirstNames";

            /// <summary>Mensaje DriverLastNames.</summary>
            public const string DriverLastNames = "GuideValidation.DriverLastNames";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "GuideValidation.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "GuideValidation.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "GuideValidation.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "GuideValidation.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "GuideValidation.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "GuideValidation.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "GuideValidation.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "GuideValidation.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "GuideValidation.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "GuideValidation.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "GuideValidation.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "GuideValidation.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "GuideValidation.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "GuideValidation.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "GuideValidation.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "GuideValidation.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "GuideValidation.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "GuideValidation.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "GuideValidation.Message019";

        }

        /// <summary>Códigos de la categoría HttpErrors.</summary>
        public static class HttpErrors
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "HttpErrors.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "HttpErrors.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "HttpErrors.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "HttpErrors.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "HttpErrors.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "HttpErrors.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "HttpErrors.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "HttpErrors.Message008";

        }

        /// <summary>Códigos de la categoría Operations.</summary>
        public static class Operations
        {
            /// <summary>Código del mensaje CompaniesListed.</summary>
            public const string CompaniesListed = "Operations.CompaniesListed";

            /// <summary>Código del mensaje CompanyChanged.</summary>
            public const string CompanyChanged = "Operations.CompanyChanged";

            /// <summary>Código del mensaje CompanyCreated.</summary>
            public const string CompanyCreated = "Operations.CompanyCreated";

            /// <summary>Código del mensaje CompanyRetrieved.</summary>
            public const string CompanyRetrieved = "Operations.CompanyRetrieved";

            /// <summary>Código del mensaje CompanyUpdated.</summary>
            public const string CompanyUpdated = "Operations.CompanyUpdated";

            /// <summary>Código del mensaje CustomerCreated.</summary>
            public const string CustomerCreated = "Operations.CustomerCreated";

            /// <summary>Código del mensaje CustomerRetrieved.</summary>
            public const string CustomerRetrieved = "Operations.CustomerRetrieved";

            /// <summary>Código del mensaje CustomerStatusUpdated.</summary>
            public const string CustomerStatusUpdated = "Operations.CustomerStatusUpdated";

            /// <summary>Código del mensaje CustomerUpdated.</summary>
            public const string CustomerUpdated = "Operations.CustomerUpdated";

            /// <summary>Código del mensaje CustomersListed.</summary>
            public const string CustomersListed = "Operations.CustomersListed";

            /// <summary>Código del mensaje DocumentQueried.</summary>
            public const string DocumentQueried = "Operations.DocumentQueried";

            /// <summary>Código del mensaje DocumentTypesListed.</summary>
            public const string DocumentTypesListed = "Operations.DocumentTypesListed";

            /// <summary>Código del mensaje ProductCreated.</summary>
            public const string ProductCreated = "Operations.ProductCreated";

            /// <summary>Código del mensaje ProductRetrieved.</summary>
            public const string ProductRetrieved = "Operations.ProductRetrieved";

            /// <summary>Código del mensaje ProductStatusUpdated.</summary>
            public const string ProductStatusUpdated = "Operations.ProductStatusUpdated";

            /// <summary>Código del mensaje ProductUpdated.</summary>
            public const string ProductUpdated = "Operations.ProductUpdated";

            /// <summary>Código del mensaje ProductsListed.</summary>
            public const string ProductsListed = "Operations.ProductsListed";

            /// <summary>Código del mensaje SeriesCreated.</summary>
            public const string SeriesCreated = "Operations.SeriesCreated";

            /// <summary>Código del mensaje SeriesListed.</summary>
            public const string SeriesListed = "Operations.SeriesListed";

            /// <summary>Código del mensaje SeriesStatusUpdated.</summary>
            public const string SeriesStatusUpdated = "Operations.SeriesStatusUpdated";

            /// <summary>Código del mensaje WebhookCreated.</summary>
            public const string WebhookCreated = "Operations.WebhookCreated";

            /// <summary>Código del mensaje WebhookDeliveriesListed.</summary>
            public const string WebhookDeliveriesListed = "Operations.WebhookDeliveriesListed";

            /// <summary>Código del mensaje WebhookEventsListed.</summary>
            public const string WebhookEventsListed = "Operations.WebhookEventsListed";

            /// <summary>Código del mensaje WebhookSecretRegenerated.</summary>
            public const string WebhookSecretRegenerated = "Operations.WebhookSecretRegenerated";

            /// <summary>Código del mensaje WebhookUpdated.</summary>
            public const string WebhookUpdated = "Operations.WebhookUpdated";

            /// <summary>Código del mensaje WebhooksListed.</summary>
            public const string WebhooksListed = "Operations.WebhooksListed";

        }

        /// <summary>Códigos de la categoría Password.</summary>
        public static class Password
        {
            /// <summary>Código del mínimo de caracteres de la contraseña.</summary>
            public const string MinimumLength = "Password.MinimumLength";

            /// <summary>Código del máximo de caracteres de la contraseña.</summary>
            public const string MaximumLength = "Password.MaximumLength";

            /// <summary>Código del mensaje RequiresLettersAndNumbers.</summary>
            public const string RequiresLettersAndNumbers = "Password.RequiresLettersAndNumbers";

        }

        /// <summary>Códigos de la categoría Product.</summary>
        public static class Product
        {
            /// <summary>Código del mensaje CodeExists.</summary>
            public const string CodeExists = "Product.CodeExists";

            /// <summary>Código del mensaje InvalidCode.</summary>
            public const string InvalidCode = "Product.InvalidCode";

            /// <summary>Código del mensaje InvalidCurrency.</summary>
            public const string InvalidCurrency = "Product.InvalidCurrency";

            /// <summary>Código del mensaje InvalidDescription.</summary>
            public const string InvalidDescription = "Product.InvalidDescription";

            /// <summary>Código del mensaje InvalidPrice.</summary>
            public const string InvalidPrice = "Product.InvalidPrice";

            /// <summary>Código del mensaje InvalidSunatCode.</summary>
            public const string InvalidSunatCode = "Product.InvalidSunatCode";

            /// <summary>Código del mensaje InvalidTaxTreatment.</summary>
            public const string InvalidTaxTreatment = "Product.InvalidTaxTreatment";

            /// <summary>Código del mensaje InvalidUnit.</summary>
            public const string InvalidUnit = "Product.InvalidUnit";

            /// <summary>Código del mensaje NotFound.</summary>
            public const string NotFound = "Product.NotFound";

            /// <summary>Código del mensaje OtherCodeExists.</summary>
            public const string OtherCodeExists = "Product.OtherCodeExists";

        }

        /// <summary>Códigos de la categoría PublicApi.</summary>
        public static class PublicApi
        {
            /// <summary>Código para un catálogo SUNAT inexistente.</summary>
            public const string SunatCatalogNotFound = "PublicApi.SunatCatalogNotFound";

            /// <summary>El enlace compartido no está disponible.</summary>
            public const string SharedDocumentUnavailable = "PublicApi.SharedDocumentUnavailable";

            /// <summary>Código del mensaje AuthenticationRequired.</summary>
            public const string AuthenticationRequired = "PublicApi.AuthenticationRequired";

            /// <summary>Código del mensaje DocumentIdempotencyRequired.</summary>
            public const string DocumentIdempotencyRequired = "PublicApi.DocumentIdempotencyRequired";

            /// <summary>Código del mensaje GuideIdempotencyRequired.</summary>
            public const string GuideIdempotencyRequired = "PublicApi.GuideIdempotencyRequired";

            /// <summary>Código del mensaje PermissionDenied.</summary>
            public const string PermissionDenied = "PublicApi.PermissionDenied";

        }

        /// <summary>Códigos de la categoría Series.</summary>
        public static class Series
        {
            /// <summary>Código del mensaje ChooseDocumentType.</summary>
            public const string ChooseDocumentType = "Series.ChooseDocumentType";

            /// <summary>Código del mensaje InvalidLastNumber.</summary>
            public const string InvalidLastNumber = "Series.InvalidLastNumber";

            /// <summary>Código del mensaje NotFound.</summary>
            public const string NotFound = "Series.NotFound";

        }

        /// <summary>Códigos de la categoría SharedErrors.</summary>
        public static class SharedErrors
        {
            /// <summary>El código de autenticación no es válido; revisar también la hora.</summary>
            public const string AuthenticatorCodeInvalidClock = "SharedErrors.AuthenticatorCodeInvalidClock";

            /// <summary>Código del mensaje AccountNotFound.</summary>
            public const string AccountNotFound = "SharedErrors.AccountNotFound";

            /// <summary>Código del mensaje AuthenticatorCodeInvalid.</summary>
            public const string AuthenticatorCodeInvalid = "SharedErrors.AuthenticatorCodeInvalid";

            /// <summary>Código del mensaje DocumentNotFound.</summary>
            public const string DocumentNotFound = "SharedErrors.DocumentNotFound";

            /// <summary>Código del mensaje GuideNotFound.</summary>
            public const string GuideNotFound = "SharedErrors.GuideNotFound";

            /// <summary>Código del mensaje OperatorUnavailable.</summary>
            public const string OperatorUnavailable = "SharedErrors.OperatorUnavailable";

            /// <summary>Código del mensaje PaymentCardOwnerRequired.</summary>
            public const string PaymentCardOwnerRequired = "SharedErrors.PaymentCardOwnerRequired";

            /// <summary>Código del mensaje RenewalOwnerRequired.</summary>
            public const string RenewalOwnerRequired = "SharedErrors.RenewalOwnerRequired";

            /// <summary>Código del mensaje UserAdministrationDenied.</summary>
            public const string UserAdministrationDenied = "SharedErrors.UserAdministrationDenied";

            /// <summary>Código del mensaje UserNotFound.</summary>
            public const string UserNotFound = "SharedErrors.UserNotFound";

            /// <summary>Código del mensaje VerificationCodeExpired.</summary>
            public const string VerificationCodeExpired = "SharedErrors.VerificationCodeExpired";

        }

        /// <summary>Códigos de la categoría Success.</summary>
        public static class Success
        {
            /// <summary>Código del mensaje AccountRegistered.</summary>
            public const string AccountRegistered = "Success.AccountRegistered";

            /// <summary>Código del mensaje CancellationRequested.</summary>
            public const string CancellationRequested = "Success.CancellationRequested";

            /// <summary>Código del mensaje Created.</summary>
            public const string Created = "Success.Created";

            /// <summary>Código del mensaje Deleted.</summary>
            public const string Deleted = "Success.Deleted";

            /// <summary>Código del mensaje DocumentResent.</summary>
            public const string DocumentResent = "Success.DocumentResent";

            /// <summary>Código del mensaje Login.</summary>
            public const string Login = "Success.Login";

            /// <summary>Código del mensaje Operation.</summary>
            public const string Operation = "Success.Operation";

            /// <summary>Código del mensaje Query.</summary>
            public const string Query = "Success.Query";

            /// <summary>Código del mensaje SessionRenewed.</summary>
            public const string SessionRenewed = "Success.SessionRenewed";

            /// <summary>Código del mensaje Updated.</summary>
            public const string Updated = "Success.Updated";

        }

        /// <summary>Códigos de la categoría TechnicalErrors.</summary>
        public static class TechnicalErrors
        {
            /// <summary>Mensaje SignatureDigestUnavailable.</summary>
            public const string SignatureDigestUnavailable = "TechnicalErrors.SignatureDigestUnavailable";


            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "TechnicalErrors.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "TechnicalErrors.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "TechnicalErrors.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "TechnicalErrors.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "TechnicalErrors.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "TechnicalErrors.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "TechnicalErrors.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "TechnicalErrors.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "TechnicalErrors.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "TechnicalErrors.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "TechnicalErrors.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "TechnicalErrors.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "TechnicalErrors.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "TechnicalErrors.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "TechnicalErrors.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "TechnicalErrors.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "TechnicalErrors.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "TechnicalErrors.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "TechnicalErrors.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "TechnicalErrors.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "TechnicalErrors.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "TechnicalErrors.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "TechnicalErrors.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "TechnicalErrors.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "TechnicalErrors.Message025";

            /// <summary>Código del mensaje Message026.</summary>
            public const string Message026 = "TechnicalErrors.Message026";

            /// <summary>Código del mensaje Message027.</summary>
            public const string Message027 = "TechnicalErrors.Message027";

            /// <summary>Código del mensaje Message028.</summary>
            public const string Message028 = "TechnicalErrors.Message028";

            /// <summary>Código del mensaje Message029.</summary>
            public const string Message029 = "TechnicalErrors.Message029";

            /// <summary>Código del mensaje Message030.</summary>
            public const string Message030 = "TechnicalErrors.Message030";

            /// <summary>Código del mensaje Message031.</summary>
            public const string Message031 = "TechnicalErrors.Message031";

            /// <summary>Código del mensaje Message032.</summary>
            public const string Message032 = "TechnicalErrors.Message032";

            /// <summary>Código del mensaje Message033.</summary>
            public const string Message033 = "TechnicalErrors.Message033";

            /// <summary>Código del mensaje Message034.</summary>
            public const string Message034 = "TechnicalErrors.Message034";

            /// <summary>Código del mensaje Message035.</summary>
            public const string Message035 = "TechnicalErrors.Message035";

            /// <summary>Código del mensaje Message036.</summary>
            public const string Message036 = "TechnicalErrors.Message036";

            /// <summary>Código del mensaje Message037.</summary>
            public const string Message037 = "TechnicalErrors.Message037";

            /// <summary>Código del mensaje Message038.</summary>
            public const string Message038 = "TechnicalErrors.Message038";

            /// <summary>Código del mensaje Message039.</summary>
            public const string Message039 = "TechnicalErrors.Message039";

            /// <summary>Código del mensaje Message040.</summary>
            public const string Message040 = "TechnicalErrors.Message040";

            /// <summary>Código del mensaje Message041.</summary>
            public const string Message041 = "TechnicalErrors.Message041";

            /// <summary>Código del mensaje Message042.</summary>
            public const string Message042 = "TechnicalErrors.Message042";

            /// <summary>Código del mensaje Message043.</summary>
            public const string Message043 = "TechnicalErrors.Message043";

            /// <summary>Código del mensaje Message044.</summary>
            public const string Message044 = "TechnicalErrors.Message044";

            /// <summary>Código del mensaje Message045.</summary>
            public const string Message045 = "TechnicalErrors.Message045";

            /// <summary>Código del mensaje Message046.</summary>
            public const string Message046 = "TechnicalErrors.Message046";

            /// <summary>Código del mensaje Message047.</summary>
            public const string Message047 = "TechnicalErrors.Message047";

            /// <summary>Código del mensaje Message048.</summary>
            public const string Message048 = "TechnicalErrors.Message048";

            /// <summary>Código del mensaje Message049.</summary>
            public const string Message049 = "TechnicalErrors.Message049";

            /// <summary>Código del mensaje Message050.</summary>
            public const string Message050 = "TechnicalErrors.Message050";

            /// <summary>Código del mensaje Message051.</summary>
            public const string Message051 = "TechnicalErrors.Message051";

            /// <summary>Código del mensaje Message052.</summary>
            public const string Message052 = "TechnicalErrors.Message052";

            /// <summary>Código del mensaje Message053.</summary>
            public const string Message053 = "TechnicalErrors.Message053";

            /// <summary>Código del mensaje Message054.</summary>
            public const string Message054 = "TechnicalErrors.Message054";

            /// <summary>Código del mensaje Message055.</summary>
            public const string Message055 = "TechnicalErrors.Message055";

            /// <summary>Código del mensaje Message056.</summary>
            public const string Message056 = "TechnicalErrors.Message056";

            /// <summary>Código del mensaje Message057.</summary>
            public const string Message057 = "TechnicalErrors.Message057";

            /// <summary>Código del mensaje Message058.</summary>
            public const string Message058 = "TechnicalErrors.Message058";

            /// <summary>Código del mensaje Message059.</summary>
            public const string Message059 = "TechnicalErrors.Message059";

            /// <summary>Código del mensaje Message060.</summary>
            public const string Message060 = "TechnicalErrors.Message060";

            /// <summary>Código del mensaje Message061.</summary>
            public const string Message061 = "TechnicalErrors.Message061";

            /// <summary>Código del mensaje Message062.</summary>
            public const string Message062 = "TechnicalErrors.Message062";

            /// <summary>Código del mensaje Message063.</summary>
            public const string Message063 = "TechnicalErrors.Message063";

            /// <summary>Código del mensaje Message064.</summary>
            public const string Message064 = "TechnicalErrors.Message064";

            /// <summary>Código del mensaje Message065.</summary>
            public const string Message065 = "TechnicalErrors.Message065";

            /// <summary>Código del mensaje Message066.</summary>
            public const string Message066 = "TechnicalErrors.Message066";

            /// <summary>Código del mensaje Message067.</summary>
            public const string Message067 = "TechnicalErrors.Message067";

            /// <summary>Código del mensaje Message068.</summary>
            public const string Message068 = "TechnicalErrors.Message068";

            /// <summary>Código del mensaje Message069.</summary>
            public const string Message069 = "TechnicalErrors.Message069";

            /// <summary>Código del mensaje Message070.</summary>
            public const string Message070 = "TechnicalErrors.Message070";

            /// <summary>Código del mensaje Message071.</summary>
            public const string Message071 = "TechnicalErrors.Message071";

            /// <summary>Código del mensaje Message072.</summary>
            public const string Message072 = "TechnicalErrors.Message072";

            /// <summary>Código del mensaje Message073.</summary>
            public const string Message073 = "TechnicalErrors.Message073";

            /// <summary>Código del mensaje Message074.</summary>
            public const string Message074 = "TechnicalErrors.Message074";

            /// <summary>Código del mensaje Message075.</summary>
            public const string Message075 = "TechnicalErrors.Message075";

            /// <summary>Código del mensaje Message076.</summary>
            public const string Message076 = "TechnicalErrors.Message076";

            /// <summary>Código del mensaje Message077.</summary>
            public const string Message077 = "TechnicalErrors.Message077";

            /// <summary>Código del mensaje Message078.</summary>
            public const string Message078 = "TechnicalErrors.Message078";

            /// <summary>Código del mensaje Message079.</summary>
            public const string Message079 = "TechnicalErrors.Message079";

            /// <summary>Código del mensaje Message080.</summary>
            public const string Message080 = "TechnicalErrors.Message080";

            /// <summary>Código del mensaje Message081.</summary>
            public const string Message081 = "TechnicalErrors.Message081";

            /// <summary>Código del mensaje Message082.</summary>
            public const string Message082 = "TechnicalErrors.Message082";

            /// <summary>Código del mensaje Message083.</summary>
            public const string Message083 = "TechnicalErrors.Message083";

            /// <summary>Código del mensaje Message084.</summary>
            public const string Message084 = "TechnicalErrors.Message084";

            /// <summary>Código del mensaje Message085.</summary>
            public const string Message085 = "TechnicalErrors.Message085";

            /// <summary>Código del mensaje Message086.</summary>
            public const string Message086 = "TechnicalErrors.Message086";

            /// <summary>Código del mensaje Message087.</summary>
            public const string Message087 = "TechnicalErrors.Message087";

            /// <summary>Código del mensaje Message088.</summary>
            public const string Message088 = "TechnicalErrors.Message088";

            /// <summary>Código del mensaje Message089.</summary>
            public const string Message089 = "TechnicalErrors.Message089";

            /// <summary>Código del mensaje Message090.</summary>
            public const string Message090 = "TechnicalErrors.Message090";

            /// <summary>Código del mensaje Message091.</summary>
            public const string Message091 = "TechnicalErrors.Message091";

            /// <summary>Código del mensaje Message092.</summary>
            public const string Message092 = "TechnicalErrors.Message092";

            /// <summary>Código del mensaje Message093.</summary>
            public const string Message093 = "TechnicalErrors.Message093";

            /// <summary>Código del mensaje Message094.</summary>
            public const string Message094 = "TechnicalErrors.Message094";

            /// <summary>Código del mensaje Message095.</summary>
            public const string Message095 = "TechnicalErrors.Message095";

            /// <summary>Código del mensaje Message096.</summary>
            public const string Message096 = "TechnicalErrors.Message096";

            /// <summary>Código del mensaje Message097.</summary>
            public const string Message097 = "TechnicalErrors.Message097";

            /// <summary>Código del mensaje Message098.</summary>
            public const string Message098 = "TechnicalErrors.Message098";

            /// <summary>Código del mensaje Message099.</summary>
            public const string Message099 = "TechnicalErrors.Message099";

            /// <summary>Código del mensaje Message100.</summary>
            public const string Message100 = "TechnicalErrors.Message100";

            /// <summary>Código del mensaje Message101.</summary>
            public const string Message101 = "TechnicalErrors.Message101";

            /// <summary>Código del mensaje Message102.</summary>
            public const string Message102 = "TechnicalErrors.Message102";

            /// <summary>Código del mensaje Message103.</summary>
            public const string Message103 = "TechnicalErrors.Message103";

            /// <summary>Código del mensaje Message104.</summary>
            public const string Message104 = "TechnicalErrors.Message104";

            /// <summary>Código del mensaje Message105.</summary>
            public const string Message105 = "TechnicalErrors.Message105";

            /// <summary>Código del mensaje Message106.</summary>
            public const string Message106 = "TechnicalErrors.Message106";

            /// <summary>Código del mensaje Message107.</summary>
            public const string Message107 = "TechnicalErrors.Message107";

            /// <summary>Código del mensaje Message108.</summary>
            public const string Message108 = "TechnicalErrors.Message108";

            /// <summary>Código del mensaje Message109.</summary>
            public const string Message109 = "TechnicalErrors.Message109";

            /// <summary>Código del mensaje Message110.</summary>
            public const string Message110 = "TechnicalErrors.Message110";

            /// <summary>Código del mensaje Message111.</summary>
            public const string Message111 = "TechnicalErrors.Message111";

            /// <summary>Código del mensaje Message112.</summary>
            public const string Message112 = "TechnicalErrors.Message112";

            /// <summary>Código del mensaje Message113.</summary>
            public const string Message113 = "TechnicalErrors.Message113";

            /// <summary>Código del mensaje Message114.</summary>
            public const string Message114 = "TechnicalErrors.Message114";

            /// <summary>Código del mensaje Message115.</summary>
            public const string Message115 = "TechnicalErrors.Message115";

            /// <summary>Código del mensaje Message116.</summary>
            public const string Message116 = "TechnicalErrors.Message116";

            /// <summary>Código del mensaje Message117.</summary>
            public const string Message117 = "TechnicalErrors.Message117";

            /// <summary>Código del mensaje Message118.</summary>
            public const string Message118 = "TechnicalErrors.Message118";

            /// <summary>Código del mensaje Message119.</summary>
            public const string Message119 = "TechnicalErrors.Message119";

            /// <summary>Código del mensaje Message120.</summary>
            public const string Message120 = "TechnicalErrors.Message120";

            /// <summary>Código del mensaje Message121.</summary>
            public const string Message121 = "TechnicalErrors.Message121";

            /// <summary>Código del mensaje Message122.</summary>
            public const string Message122 = "TechnicalErrors.Message122";

            /// <summary>Código del mensaje Message123.</summary>
            public const string Message123 = "TechnicalErrors.Message123";

            /// <summary>Código del mensaje Message124.</summary>
            public const string Message124 = "TechnicalErrors.Message124";

            /// <summary>Código del mensaje Message125.</summary>
            public const string Message125 = "TechnicalErrors.Message125";

            /// <summary>Código del mensaje Message126.</summary>
            public const string Message126 = "TechnicalErrors.Message126";

            /// <summary>Código del mensaje Message127.</summary>
            public const string Message127 = "TechnicalErrors.Message127";

            /// <summary>Código del mensaje Message128.</summary>
            public const string Message128 = "TechnicalErrors.Message128";

        }

        /// <summary>Códigos de la categoría TechnicalLogs.</summary>
        public static class TechnicalLogs
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "TechnicalLogs.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "TechnicalLogs.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "TechnicalLogs.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "TechnicalLogs.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "TechnicalLogs.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "TechnicalLogs.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "TechnicalLogs.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "TechnicalLogs.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "TechnicalLogs.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "TechnicalLogs.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "TechnicalLogs.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "TechnicalLogs.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "TechnicalLogs.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "TechnicalLogs.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "TechnicalLogs.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "TechnicalLogs.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "TechnicalLogs.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "TechnicalLogs.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "TechnicalLogs.Message019";

            /// <summary>Código del mensaje Message020.</summary>
            public const string Message020 = "TechnicalLogs.Message020";

            /// <summary>Código del mensaje Message021.</summary>
            public const string Message021 = "TechnicalLogs.Message021";

            /// <summary>Código del mensaje Message022.</summary>
            public const string Message022 = "TechnicalLogs.Message022";

            /// <summary>Código del mensaje Message023.</summary>
            public const string Message023 = "TechnicalLogs.Message023";

            /// <summary>Código del mensaje Message024.</summary>
            public const string Message024 = "TechnicalLogs.Message024";

            /// <summary>Código del mensaje Message025.</summary>
            public const string Message025 = "TechnicalLogs.Message025";

            /// <summary>Código del mensaje Message026.</summary>
            public const string Message026 = "TechnicalLogs.Message026";

            /// <summary>Código del mensaje Message027.</summary>
            public const string Message027 = "TechnicalLogs.Message027";

            /// <summary>Código del mensaje Message028.</summary>
            public const string Message028 = "TechnicalLogs.Message028";

            /// <summary>Código del mensaje Message029.</summary>
            public const string Message029 = "TechnicalLogs.Message029";

            /// <summary>Código del mensaje Message030.</summary>
            public const string Message030 = "TechnicalLogs.Message030";

            /// <summary>Código del mensaje Message031.</summary>
            public const string Message031 = "TechnicalLogs.Message031";

            /// <summary>Código del mensaje Message032.</summary>
            public const string Message032 = "TechnicalLogs.Message032";

            /// <summary>Código del mensaje Message033.</summary>
            public const string Message033 = "TechnicalLogs.Message033";

            /// <summary>Código del mensaje Message034.</summary>
            public const string Message034 = "TechnicalLogs.Message034";

            /// <summary>Código del mensaje Message035.</summary>
            public const string Message035 = "TechnicalLogs.Message035";

            /// <summary>Código del mensaje Message036.</summary>
            public const string Message036 = "TechnicalLogs.Message036";

            /// <summary>Código del mensaje Message037.</summary>
            public const string Message037 = "TechnicalLogs.Message037";

            /// <summary>Código del mensaje Message038.</summary>
            public const string Message038 = "TechnicalLogs.Message038";

            /// <summary>Código del mensaje Message039.</summary>
            public const string Message039 = "TechnicalLogs.Message039";

            /// <summary>Código del mensaje Message040.</summary>
            public const string Message040 = "TechnicalLogs.Message040";

            /// <summary>Código del mensaje Message041.</summary>
            public const string Message041 = "TechnicalLogs.Message041";

            /// <summary>Código del mensaje Message042.</summary>
            public const string Message042 = "TechnicalLogs.Message042";

            /// <summary>Código del mensaje Message043.</summary>
            public const string Message043 = "TechnicalLogs.Message043";

            /// <summary>Código del mensaje Message044.</summary>
            public const string Message044 = "TechnicalLogs.Message044";

            /// <summary>Código del mensaje Message045.</summary>
            public const string Message045 = "TechnicalLogs.Message045";

            /// <summary>Código del mensaje Message046.</summary>
            public const string Message046 = "TechnicalLogs.Message046";

            /// <summary>Código del mensaje Message047.</summary>
            public const string Message047 = "TechnicalLogs.Message047";

            /// <summary>Código del mensaje Message048.</summary>
            public const string Message048 = "TechnicalLogs.Message048";

            /// <summary>Código del mensaje Message049.</summary>
            public const string Message049 = "TechnicalLogs.Message049";

            /// <summary>Código del mensaje Message050.</summary>
            public const string Message050 = "TechnicalLogs.Message050";

        }

        /// <summary>Códigos de la categoría TechnicalTemplates.</summary>
        public static class TechnicalTemplates
        {
            /// <summary>Código del mensaje Message001.</summary>
            public const string Message001 = "TechnicalTemplates.Message001";

            /// <summary>Código del mensaje Message002.</summary>
            public const string Message002 = "TechnicalTemplates.Message002";

            /// <summary>Código del mensaje Message003.</summary>
            public const string Message003 = "TechnicalTemplates.Message003";

            /// <summary>Código del mensaje Message004.</summary>
            public const string Message004 = "TechnicalTemplates.Message004";

            /// <summary>Código del mensaje Message005.</summary>
            public const string Message005 = "TechnicalTemplates.Message005";

            /// <summary>Código del mensaje Message006.</summary>
            public const string Message006 = "TechnicalTemplates.Message006";

            /// <summary>Código del mensaje Message007.</summary>
            public const string Message007 = "TechnicalTemplates.Message007";

            /// <summary>Código del mensaje Message008.</summary>
            public const string Message008 = "TechnicalTemplates.Message008";

            /// <summary>Código del mensaje Message009.</summary>
            public const string Message009 = "TechnicalTemplates.Message009";

            /// <summary>Código del mensaje Message010.</summary>
            public const string Message010 = "TechnicalTemplates.Message010";

            /// <summary>Código del mensaje Message011.</summary>
            public const string Message011 = "TechnicalTemplates.Message011";

            /// <summary>Código del mensaje Message012.</summary>
            public const string Message012 = "TechnicalTemplates.Message012";

            /// <summary>Código del mensaje Message013.</summary>
            public const string Message013 = "TechnicalTemplates.Message013";

            /// <summary>Código del mensaje Message014.</summary>
            public const string Message014 = "TechnicalTemplates.Message014";

            /// <summary>Código del mensaje Message015.</summary>
            public const string Message015 = "TechnicalTemplates.Message015";

            /// <summary>Código del mensaje Message016.</summary>
            public const string Message016 = "TechnicalTemplates.Message016";

            /// <summary>Código del mensaje Message017.</summary>
            public const string Message017 = "TechnicalTemplates.Message017";

            /// <summary>Código del mensaje Message018.</summary>
            public const string Message018 = "TechnicalTemplates.Message018";

            /// <summary>Código del mensaje Message019.</summary>
            public const string Message019 = "TechnicalTemplates.Message019";

        }

        /// <summary>Códigos de la categoría Webhook.</summary>
        public static class Webhook
        {
            /// <summary>Código del mensaje InvalidEvents.</summary>
            public const string InvalidEvents = "Webhook.InvalidEvents";

            /// <summary>Código del evento de estado de comprobante.</summary>
            public const string DocumentStatusChanged = "Webhook.DocumentStatusChanged";

            /// <summary>Código del evento de estado de guía.</summary>
            public const string GuideStatusChanged = "Webhook.GuideStatusChanged";

            /// <summary>Código del mensaje InvalidUrl.</summary>
            public const string InvalidUrl = "Webhook.InvalidUrl";

            /// <summary>Código del mensaje NotFound.</summary>
            public const string NotFound = "Webhook.NotFound";

        }

    }
}