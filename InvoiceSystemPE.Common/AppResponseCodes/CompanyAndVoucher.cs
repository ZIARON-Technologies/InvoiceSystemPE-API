namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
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
    }
}