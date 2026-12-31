# API pública v1

Base: `/api/v1`. Este contrato está destinado a servidores de integradores, POS y sistemas de venta. Las operaciones
administrativas del panel no forman parte de esta API.

## Autenticación y seguridad

Envía la API key en cada solicitud mediante la cabecera `X-Api-Key`:

```http
X-Api-Key: isp_live_TU_PREFIJO_TU_SECRETO
```

Cada key pertenece a una sola empresa y ambiente (`test` o `live`). Nunca se debe incorporar en JavaScript, una
aplicación móvil distribuida ni un repositorio: el POS debe llamar a su propio servidor y este a InvoiceSystemPE.
Las claves se crean, se limitan y se revocan desde el panel. Si una key se filtra, revócala y genera una nueva.

Las respuestas JSON usan el envoltorio `ApiResponse`: `status` indica éxito, `value` contiene los datos, `message` describe el resultado y `errorCode` contiene el código de error cuando corresponde. `messageCode` identifica el mensaje en el catálogo; puede omitirse si el texto proviene de un tercero. Los errores por campo se devuelven en `metadata`, con sus identificadores opcionales en `messageCodes`. No se exponen datos de otra empresa.

Las rutas de errores por campo usan índices desde cero: `items[0].cantidad` señala el primer ítem. Un error de formato JSON puede llevar el prefijo `$`, por ejemplo `$.items[0].cantidad`; ambos formatos identifican el mismo campo. Los textos y códigos recibidos de SUNAT se conservan como datos del proveedor, y no se les asigna un código interno inventado.

Por ejemplo, una emisión sin clave de idempotencia devuelve HTTP `400`:

```json
{
  "status": false,
  "value": null,
  "message": "Revisa los datos marcados.",
  "errorCode": "400",
  "metadata": { "claveIdempotencia": ["Proporciona una clave única para identificar esta emisión y sus reintentos."] },
  "messageCode": "Error.InvalidData",
  "messageCodes": { "claveIdempotencia": ["PublicApi.DocumentIdempotencyRequired"] }
}
```

Se usan `401` para credenciales ausentes o inválidas, `403` para acceso no permitido, `409` para conflictos y `429` para límites de solicitudes. El estado HTTP y `errorCode` deben manejarse además de los códigos de mensaje. Los archivos descargables mantienen su contenido y tipo MIME, sin envoltorio JSON.

## Emitir un comprobante

`POST /api/v1/comprobantes` emite una factura electrónica, boleta electrónica, nota de crédito electrónica o nota de
débito electrónica. Usa siempre una `claveIdempotencia` generada por el sistema integrador para cada venta. Si se
reintenta la misma petición por un corte de red, InvoiceSystemPE devuelve el comprobante ya creado y nunca numera otro.

```http
POST /api/v1/comprobantes
Content-Type: application/json
X-Api-Key: isp_live_TU_PREFIJO_TU_SECRETO
```

```json
{
  "tipoDocumento": "03",
  "serie": "B001",
  "moneda": "PEN",
  "cliente": {
    "idPublico": null,
    "tipoDocumento": "1",
    "numeroDocumento": "71018337",
    "nombre": "Cliente de ejemplo",
    "direccion": null,
    "correo": "cliente@ejemplo.pe"
  },
  "items": [
    {
      "codigo": "SERV-001",
      "descripcion": "Servicio de ejemplo",
      "unidadMedida": "NIU",
      "cantidad": 1,
      "precioUnitario": 118.00,
      "tipoAfectacionIgv": "10",
      "descuentoPorcentaje": 0,
      "afectoIcbper": false,
      "codigoProductoSunat": null
    }
  ],
  "descuentoGlobalPorcentaje": 0,
  "formaPago": "Contado",
  "cuotas": [],
  "fechaVencimiento": null,
  "observaciones": null,
  "claveIdempotencia": "venta-pos-20261119-000001",
  "enviarAhora": true,
  "fechaEmision": null,
  "nota": null
}
```

La respuesta exitosa es `201 Created`; su propiedad `value` incluye el identificador público, serie, número y estado SUNAT. Guarda ese
`idPublico`: es el único identificador que debe conservar el integrador para consultar el comprobante. El `Id` interno
de la base de datos nunca se expone.

Para una factura electrónica el cliente debe tener RUC y se puede enviar `formaPago: "Credito"` con sus cuotas. Para
notas, `tipoDocumento` es `07` u `08` y `nota` debe indicar el comprobante aceptado que se modifica, su motivo y el
sustento. Las reglas completas de SUNAT siguen vigentes para 2027.

## Consultar un comprobante

`GET /api/v1/comprobantes/{idPublico}` devuelve el detalle del comprobante de la misma empresa asociada a la key.
No existe acceso entre empresas, aunque se conozca un identificador válido.

```http
GET /api/v1/comprobantes/11111111-2222-3333-4444-555555555555
X-Api-Key: isp_live_TU_PREFIJO_TU_SECRETO
```

La propiedad `value` muestra el estado enviado a SUNAT, totales, ítems, cuotas y disponibilidad de XML/CDR. Las rutas de descarga son `GET /api/v1/comprobantes/{idPublico}/xml`, `/cdr` y `/pdf`; requieren permiso de consulta. Las guías tienen rutas equivalentes bajo `/api/v1/guias-remision/{idPublico}`. Las descargas devuelven el archivo cuando está disponible y una respuesta JSON de error en caso contrario.

## Pruebas e integración

1. Crea una API key de ambiente `test` en una empresa de pruebas con un plan que permita API pública.
2. Define `baseUrl` y `apiKey` como variables locales en Postman o en el almacén secreto de tu servidor.
3. Emite una boleta de prueba con una clave de idempotencia nueva.
4. Repite exactamente la petición y verifica que no se genera una segunda numeración. La colección conserva `claveIdempotencia` entre reintentos y guarda `value.idPublico` en `comprobanteId`; vacía `claveIdempotencia` antes de registrar una venta distinta.
5. Consulta el `idPublico` recibido y verifica su estado antes de mostrarlo como aceptado al cliente.

La colección Postman de esta carpeta no debe contener una key real.