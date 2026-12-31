namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Etiquetas de las representaciones impresas.</summary>
    public static class DocumentLabels
    {
        /// <summary>Etiqueta Description.</summary>
        public const string Description = "Descripción";

        /// <summary>Etiqueta QuantityShort.</summary>
        public const string QuantityShort = "Cant.";

        /// <summary>Etiqueta Total.</summary>
        public const string Total = "Total";

        /// <summary>Etiqueta Invoice.</summary>
        public const string Invoice = "Factura electrónica";

        /// <summary>Etiqueta Receipt.</summary>
        public const string Receipt = "Boleta electrónica";

        /// <summary>Etiqueta CreditNote.</summary>
        public const string CreditNote = "Nota de crédito electrónica";

        /// <summary>Etiqueta DebitNote.</summary>
        public const string DebitNote = "Nota de débito electrónica";

        /// <summary>Etiqueta ElectronicDocument.</summary>
        public const string ElectronicDocument = "Comprobante electrónico";

        /// <summary>Etiqueta TransferDetails.</summary>
        public const string TransferDetails = "Datos del traslado";

        /// <summary>Etiqueta IssueDate.</summary>
        public const string IssueDate = "Fecha de emisión";

        /// <summary>Etiqueta CarrierDelivery.</summary>
        public const string CarrierDelivery = "Entrega al transportista";

        /// <summary>Etiqueta TransferStart.</summary>
        public const string TransferStart = "Inicio del traslado";

        /// <summary>Etiqueta Reason.</summary>
        public const string Reason = "Motivo";

        /// <summary>Etiqueta TransportMode.</summary>
        public const string TransportMode = "Modalidad";

        /// <summary>Sufijo para vehículos M1 o L.</summary>
        public const string SmallVehicleSuffix = " (vehículo M1 o L)";

        /// <summary>Etiqueta PublicTransport.</summary>
        public const string PublicTransport = "Transporte público";

        /// <summary>Etiqueta PrivateTransport.</summary>
        public const string PrivateTransport = "Transporte privado";

        /// <summary>Etiqueta FreightPayer.</summary>
        public const string FreightPayer = "Paga el flete";

        /// <summary>Etiqueta GrossWeight.</summary>
        public const string GrossWeight = "Peso bruto";

        /// <summary>Etiqueta Parties.</summary>
        public const string Parties = "Partes";

        /// <summary>Etiqueta Sender.</summary>
        public const string Sender = "Remitente";

        /// <summary>Etiqueta Recipient.</summary>
        public const string Recipient = "Destinatario";

        /// <summary>Etiqueta Supplier.</summary>
        public const string Supplier = "Proveedor";

        /// <summary>Etiqueta Buyer.</summary>
        public const string Buyer = "Comprador";

        /// <summary>Etiqueta Route.</summary>
        public const string Route = "Recorrido";

        /// <summary>Etiqueta Origin.</summary>
        public const string Origin = "Partida";

        /// <summary>Etiqueta Destination.</summary>
        public const string Destination = "Llegada";

        /// <summary>Etiqueta Transport.</summary>
        public const string Transport = "Transporte";

        /// <summary>Etiqueta Carrier.</summary>
        public const string Carrier = "Transportista";

        /// <summary>Etiqueta MtcRegistration.</summary>
        public const string MtcRegistration = "Registro MTC";

        /// <summary>Etiqueta Vehicle.</summary>
        public const string Vehicle = "Vehículo";

        /// <summary>Etiqueta Driver.</summary>
        public const string Driver = "Conductor";

        /// <summary>Etiqueta RelatedDocuments.</summary>
        public const string RelatedDocuments = "Documentos relacionados";

        /// <summary>Etiqueta ItemNumber.</summary>
        public const string ItemNumber = "N°";

        /// <summary>Etiqueta Code.</summary>
        public const string Code = "Código";

        /// <summary>Etiqueta Goods.</summary>
        public const string Goods = "Bien trasladado";

        /// <summary>Etiqueta Quantity.</summary>
        public const string Quantity = "Cantidad";

        /// <summary>Etiqueta UnitShort.</summary>
        public const string UnitShort = "Und.";

        /// <summary>Etiqueta GuideRepresentation.</summary>
        public const string GuideRepresentation = "Representación impresa de la Guía de Remisión Electrónica";

        /// <summary>Etiqueta SenderGuide.</summary>
        public const string SenderGuide = "GUÍA DE REMISIÓN ELECTRÓNICA REMITENTE";

        /// <summary>Etiqueta CarrierGuide.</summary>
        public const string CarrierGuide = "GUÍA DE REMISIÓN ELECTRÓNICA TRANSPORTISTA";

        /// <summary>Etiqueta Pending.</summary>
        public const string Pending = "Pendiente";

        /// <summary>Etiqueta Client.</summary>
        public const string Client = "Cliente";

        /// <summary>Etiqueta IdentityDocument.</summary>
        public const string IdentityDocument = "Documento";

        /// <summary>Etiqueta Address.</summary>
        public const string Address = "Dirección";

        /// <summary>Etiqueta Currency.</summary>
        public const string Currency = "Moneda";

        /// <summary>Etiqueta PaymentMethod.</summary>
        public const string PaymentMethod = "Forma de pago";

        /// <summary>Etiqueta DueDate.</summary>
        public const string DueDate = "Fecha de vencimiento";

        /// <summary>Etiqueta Cash.</summary>
        public const string Cash = "Contado";

        /// <summary>Etiqueta Credit.</summary>
        public const string Credit = "Crédito";

        /// <summary>Etiqueta UnitPrice.</summary>
        public const string UnitPrice = "P. unit.";

        /// <summary>Etiqueta TaxedOperations.</summary>
        public const string TaxedOperations = "Op. gravadas";

        /// <summary>Etiqueta ExemptOperations.</summary>
        public const string ExemptOperations = "Op. exoneradas";

        /// <summary>Etiqueta UnaffectedOperations.</summary>
        public const string UnaffectedOperations = "Op. inafectas";

        /// <summary>Etiqueta FreeOperations.</summary>
        public const string FreeOperations = "Op. gratuitas";

        /// <summary>Etiqueta ExportOperations.</summary>
        public const string ExportOperations = "Op. exportación";

        /// <summary>Etiqueta Discounts.</summary>
        public const string Discounts = "Descuentos";

        /// <summary>Etiqueta DiscountShort (columna del A4).</summary>
        public const string DiscountShort = "Desc.";

        /// <summary>Etiqueta ItemDiscount (línea bajo el ítem en el ticket).</summary>
        public const string ItemDiscount = "Descuento";

        /// <summary>Etiqueta GlobalDiscount.</summary>
        public const string GlobalDiscount = "Descuento global";

        /// <summary>Etiqueta TotalDiscounts (descuentos de los ítems, con IGV).</summary>
        public const string TotalDiscounts = "Total descuentos";

        /// <summary>Etiqueta ItemCount.</summary>
        public const string ItemCount = "N.° de ítems:";

        /// <summary>Etiqueta Igv.</summary>
        public const string Igv = "IGV ({0:0.##} %)";

        /// <summary>Etiqueta Icbper.</summary>
        public const string Icbper = "ICBPER";

        /// <summary>Etiqueta SalePrice.</summary>
        public const string SalePrice = "Precio de venta";

        /// <summary>Etiqueta Advances.</summary>
        public const string Advances = "Anticipos";

        /// <summary>Etiqueta AmountInWords.</summary>
        public const string AmountInWords = "SON:";

        /// <summary>Etiqueta ModifiedDocument.</summary>
        public const string ModifiedDocument = "Documento que modifica";

        /// <summary>Etiqueta Installments.</summary>
        public const string Installments = "Cuotas";

        /// <summary>Etiqueta Installment.</summary>
        public const string Installment = "Cuota {0}: {1} {2} vence el {3}";

        /// <summary>Etiqueta Soles.</summary>
        public const string Soles = "Soles (PEN)";

        /// <summary>Etiqueta Dollars.</summary>
        public const string Dollars = "Dólares (USD)";

        /// <summary>Etiqueta RucShort.</summary>
        public const string RucShort = "RUC";

        /// <summary>Etiqueta Observations.</summary>
        public const string Observations = "Observaciones";

        /// <summary>Etiqueta DniShort.</summary>
        public const string DniShort = "DNI";

        /// <summary>Etiqueta ForeignCardShort.</summary>
        public const string ForeignCardShort = "C.E.";

        /// <summary>Etiqueta PassportShort.</summary>
        public const string PassportShort = "Pasaporte";

        /// <summary>Etiqueta StatusAccepted.</summary>
        public const string StatusAccepted = "Aceptado";

        /// <summary>Etiqueta StatusAcceptedWithObservations.</summary>
        public const string StatusAcceptedWithObservations = "Aceptado con observaciones";

        /// <summary>Etiqueta StatusRejected.</summary>
        public const string StatusRejected = "Rechazado";

        /// <summary>Etiqueta StatusVoided.</summary>
        public const string StatusVoided = "Anulado";

        /// <summary>Etiqueta StatusSendError.</summary>
        public const string StatusSendError = "Error de envío";

        /// <summary>Etiqueta StatusSent.</summary>
        public const string StatusSent = "Enviado a SUNAT";

        /// <summary>Etiqueta StatusPending.</summary>
        public const string StatusPending = "Por enviar";
    }
}