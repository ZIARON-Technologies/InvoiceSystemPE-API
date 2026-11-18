namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Operación del servicio web de SUNAT.
/// </summary>
public enum OperacionSunat : byte
{
    SendBill = 1,
    SendSummary = 2,
    GetStatus = 3
}