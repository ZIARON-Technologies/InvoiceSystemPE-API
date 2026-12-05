using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>
/// Verifica las notificaciones de Izipay con <see cref="FirmaIzipay"/> y lee del <c>payloadHttp</c> firmado (no del resto
/// del cuerpo) el código, la transacción, el comercio y la única orden. Rechaza propiedades duplicadas, otro comercio o más
/// de una orden. No conserva la tarjeta enmascarada ni los datos del comprador.
/// </summary>
/// <param name="opciones">Configuración de Izipay.</param>
public sealed class VerificadorNotificacionIzipay(IOptions<OpcionesSesionIzipay> opciones) : IVerificadorNotificacionIzipay
{
    /// <summary>Largo mínimo exigido a la clave hash.</summary>
    private const int LargoMinimoClave = 16;

    /// <inheritdoc />
    public bool Disponible()
    {
        var o = opciones.Value;
        return o.Habilitado && o.NotificacionesHabilitadas && o.MaxBytesNotificacion > 0 && !string.IsNullOrWhiteSpace(o.CodigoComercio) && o.ClaveHash is { Length: >= LargoMinimoClave };
    }

    /// <inheritdoc />
    public NotificacionIzipay Verificar(string payloadHttp, string firma)
    {
        var o = opciones.Value;
        if (!Disponible() || !FirmaIzipay.Verificar(payloadHttp, firma, o.ClaveHash))
        {
            return null;
        }

        try
        {
            using var documento = JsonDocument.Parse(payloadHttp);
            var raiz = documento.RootElement;
            if (FirmaIzipay.TienePropiedadesDuplicadas(raiz))
            {
                return null;
            }

            var respuesta = raiz.GetProperty("response");
            var ordenes = respuesta.GetProperty("order");
            if (respuesta.GetProperty("merchant").GetProperty("merchantCode").GetString() != o.CodigoComercio || ordenes.ValueKind != JsonValueKind.Array || ordenes.GetArrayLength() != 1)
            {
                return null;
            }

            var orden = ordenes[0];
            if (!decimal.TryParse(orden.GetProperty("amount").GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var importe))
            {
                return null;
            }

            return new NotificacionIzipay(raiz.GetProperty("code").GetString(), raiz.GetProperty("transactionId").GetString(), orden.GetProperty("orderNumber").GetString(), orden.GetProperty("currency").GetString(), importe);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}