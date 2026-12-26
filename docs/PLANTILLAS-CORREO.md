# Plantillas de correo

Las plantillas de InvoiceSystemPE se mantienen dentro de
`InvoiceSystemPE.Infrastructure/Correo/Plantillas`. Cada operación tiene un archivo HTML y otro de texto plano;
ambos se incorporan como recursos incrustados al ensamblado durante la compilación. Por ello se despliegan con la
API sin rutas físicas, copias manuales ni acceso a la base de datos.

## Diseño y seguridad

- `base.html` y `base.txt` contienen el marco común: cabecera oscura con la marca (`Correo:NombreRemitente`) y
  "Facturación electrónica", el cuerpo en tarjeta y el pie (mensaje automático, `Correo:CorreoSoporte` y la firma de la
  empresa con su web `Correo:UrlEmpresa`).
- **Modo claro y oscuro:** los colores del modo claro van en línea (`style`) y el modo oscuro en el `<style>` de
  `base.html` con `@media (prefers-color-scheme: dark)` y los selectores `[data-ogsc]` de Outlook. Cada elemento lleva
  su clase: `texto`, `suave`, `cuerpo`, `caja`, `codigo`, `linea`, `enlace`. Apple Mail y Outlook para celular o Mac
  respetan el modo oscuro; Gmail y Outlook web aplican su propia inversión, por eso los colores mantienen contraste en
  ambos casos (cabecera oscura fija, sin imágenes con fondo).
- La plantilla de cada operación contiene solamente su contenido específico: confirmación, restablecimiento,
  código, aviso de seguridad, comprobante o alerta.
- Los valores se escriben con marcadores `{{nombre}}`. `PlantillasCorreo` escapa cada valor al crear HTML; por tanto,
  información proveniente de personas usuarias, clientes o SUNAT no puede inyectar etiquetas, enlaces ni scripts.
- Solo `{{contenido}}`, `{{soporte}}` y `{{boton}}` representan fragmentos HTML construidos por el servidor. No se
  deben reutilizar para texto ingresado por usuarios.
- Se genera siempre una alternativa de texto plano para clientes de correo que bloquean HTML.

No se guardan en Base64. HTML y texto plano son UTF-8: Base64 aumenta el tamaño, dificulta una revisión en control de
versiones y no protege información. El contenido se revisa y versiona junto con el código; las URLs, remitente,
marca y correo de soporte provienen de la sección no secreta `Correo`.

## Textos centralizados

Los textos y las etiquetas de correo están en `AppResponseMessages.EmailBody` y `EmailContent`, con identificadores en `AppResponseCodes.Messages`. Las plantillas conservan su estructura y usan marcadores `{{msg...}}`; `PlantillasCorreo.MensajesPlantilla` los vincula con el catálogo antes de sustituir los datos del destinatario. Por ejemplo, `{{msgVerificationSafety}}` corresponde a `EmailBody.VerificationSafety`.

Para cambiar un texto, modifica el catálogo y conserva sus marcadores de datos, como `{{nombre}}` y `{{marca}}`. Al agregar un texto, define también su código y registra el marcador en `MensajesPlantilla`. Los mensajes insertados desde el catálogo forman parte del código confiable de la aplicación; no se deben cargar desde datos ingresados por usuarios. Comprueba las versiones HTML y texto y ejecuta `PlantillasCorreoTests` y la prueba de cobertura del catálogo.
## Marcadores disponibles

| Plantilla | Marcadores propios |
|---|---|
| `confirmacion` | `{{nombre}}`, `{{minutos}}`, `{{enlace}}` |
| `restablecimiento` | `{{nombre}}`, `{{minutos}}`, `{{enlace}}` |
| `codigo` | `{{nombre}}`, `{{codigo}}`, `{{minutos}}`, `{{proposito}}` |
| `aviso-seguridad` | `{{nombre}}`, `{{titulo}}`, `{{descripcion}}`, `{{fecha}}`, `{{origen}}`, `{{enlace}}` |
| `comprobante` | `{{nombre}}`, `{{tipo}}`, `{{tipoMinuscula}}`, `{{serieNumero}}`, `{{emisor}}`, `{{ruc}}`, `{{fecha}}`, `{{total}}` |
| `alerta` | `{{nombre}}`, `{{titulo}}`, `{{mensaje}}`, `{{boton}}` (certificado por vencer y aviso de renovación del plan) |

En la plantilla base se usan `{{asunto}}`, `{{resumen}}`, `{{marca}}`, `{{empresa}}`, `{{contenido}}`,
`{{soporte}}` y `{{firmaEmpresa}}` (nombre de la empresa y su web enlazada). Antes de introducir un marcador, se debe añadir su valor en `PlantillasCorreo`; un marcador sin valor
no debe quedar visible en un correo enviado.

## Estructura de la carpeta

Todo está en `InvoiceSystemPE.Infrastructure/Correo/Plantillas`:

```
Plantillas/
  base.html, base.txt        marco común (cabecera, tarjeta y pie)
  codigo.html, codigo.txt    plantilla de cada correo con los parámetros {{...}}
  ...
  VistaPrevia/
    codigo.html              el correo ya armado con datos ficticios, para abrir en el navegador
    ...
```

- `<correo>.html` es la plantilla HTML con los parámetros que se reemplazan al enviar.
- `<correo>.txt` es la versión de **texto plano** del mismo correo, con los mismos parámetros. Se envía junto al HTML
  (los correos llevan las dos versiones) para los clientes que no muestran HTML y porque mejora la entrega.
- `VistaPrevia/<correo>.html` es solo para verlo: se abre con doble clic en el navegador; con el tema oscuro del
  sistema se ve el modo oscuro. No se incrusta en la API (el `EmbeddedResource` solo toma los archivos de la carpeta
  principal). Se regenera después de cambiar una plantilla:

```
dotnet test InvoiceSystemPE.IntegrationTests --filter "Name=Generar_vista_previa"
```

## Agregar una operación nueva

1. Crear un `record` derivado de `MensajeCorreo` en `Domain/Correo` sin secretos ni datos innecesarios.
2. Crear `<nombre>.html` y `<nombre>.txt` en esta carpeta.
3. Registrar el caso y sus marcadores en `PlantillasCorreo`.
4. Enviar solo mediante `IServicioCorreo`; el proveedor real sigue siendo intercambiable detrás de `IEnvioCorreo`.
5. Probar primero con `Correo:Transporte = CarpetaLocal` en Development. Los `.eml` quedan fuera del repositorio.
6. Agregar el mensaje de ejemplo en `VistaPreviaCorreos` y regenerar `Plantillas/VistaPrevia`.

El envío real usa Azure Communication Services (`Correo:Transporte = Azure`) desde
`DoNotReply@notificaciones.ziaron.com`; ver el README. No se debe activar `Correo:RequiereConfirmacion` en un ambiente
sin una entrega de correo verificable.