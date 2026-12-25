namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de empresas y comprobantes de pago.</summary>
    public static class CompanyAndVoucher
    {
        /// <summary>Mensaje RequiredLegalName.</summary>
        public const string RequiredLegalName = "Escribe la razón social (como figura en SUNAT).";

        /// <summary>Mensaje RequiredAddress.</summary>
        public const string RequiredAddress = "Escribe la dirección del domicilio fiscal.";

        /// <summary>Mensaje VoucherRejected.</summary>
        public const string VoucherRejected = "El voucher fue rechazado. Para enviar otra evidencia, crea una nueva orden y revisa las condiciones.";

        /// <summary>Mensaje VoucherAlreadyExists.</summary>
        public const string VoucherAlreadyExists = "Esta orden ya tiene un voucher. Consulta su estado.";
    }
}