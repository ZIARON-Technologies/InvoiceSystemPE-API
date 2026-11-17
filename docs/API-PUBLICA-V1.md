# API pública v1

Base: `/api/v1`. Se autentica con la cabecera `X-Api-Key`; nunca envíes la key desde una aplicación web pública.
Cada key está limitada a una empresa y a un ambiente (`test` o `live`). La API mantiene compatibilidad dentro de v1;
un cambio incompatible aparecerá bajo `/api/v2`.

## Emisión

`POST /api/v1/comprobantes` emite factura, boleta o nota. Envía una clave única en `claveIdempotencia` para que un
reintento no duplique el comprobante. La respuesta exitosa es `201` y contiene el comprobante con su estado SUNAT.

`GET /api/v1/comprobantes/{idPublico}` consulta el comprobante de la misma empresa. No se aceptan IDs internos.

Errores: `401` key inexistente/vencida/revocada, `403` plan sin API o límite alcanzado, `409` conflicto, `429` límite
de peticiones. Los detalles se devuelven en `ProblemDetails` con un mensaje claro.

Importa `InvoiceSystemPE-API-v1.postman_collection.json` en Postman y define `baseUrl` y `apiKey`. Nunca subas esa
colección con una key real.
