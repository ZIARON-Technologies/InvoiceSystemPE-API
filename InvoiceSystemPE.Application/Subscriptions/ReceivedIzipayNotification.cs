namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Notificación de Izipay tal como llegó (sin interpretar).</summary>
/// <param name="HeaderTransaction">Cabecera <c>transactionId</c>.</param>
/// <param name="BodyTransaction">Campo <c>transactionId</c> del cuerpo.</param>
/// <param name="PayloadHttp">Campo <c>payloadHttp</c>: texto original firmado.</param>
/// <param name="Signature">Campo <c>signature</c>.</param>
public sealed record ReceivedIzipayNotification(string HeaderTransaction, string BodyTransaction, string PayloadHttp, string Signature);