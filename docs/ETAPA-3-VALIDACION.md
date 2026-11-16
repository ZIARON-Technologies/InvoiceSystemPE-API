# Relevo y validación de la Etapa 3

Actualizado el **13 nov 2026**. No hay commit, push ni PR autorizados: todos los cambios están en los *working trees* de `feature/etapa-3`.

## Estado comprobado

- API: `dotnet build InvoiceSystemPE.sln --no-restore` correcto antes de volver a levantar WebAPI.
- API: `dotnet test InvoiceSystemPE.sln --no-restore` correcto: **204 unitarias** y **50 de integración**.
- UI: `npm run build` correcto y `npm test -- --watch=false` correcto: **66 pruebas**.
- C#: revisado globalmente; no hay archivos `.cs` con salto de línea o línea vacía final.

## Implementado para revisar

1. Notas 07/08: validación 2027, XML, firma, emisión, listas y PDF.
2. RA y RC: creación desde anulación, XML, firma, `sendSummary`, ticket, `getStatus` y Worker.
3. Caso 1033: consulta `getStatusCdr` en producción.
4. PDF A4 y ticket de 80 mm con QR mediante QuestPDF/QRCoder.
5. UI: notas desde el comprobante origen, anulación con motivo y confirmación, listados de notas, lotes y descargas PDF.
6. Swagger: se agregaron resúmenes a endpoints faltantes; se debe revisar visualmente la documentación completa.

## Pendiente antes de dar visto bueno

1. Validar RA y RC contra XSD oficial y crear sus pruebas automatizadas.
2. Revisar el selector de motivo de nota: la UI actual preselecciona `01`; debe elegirse catálogo 09/10 según el caso antes de aprobar.
3. Abrir Swagger y auditar cada endpoint; completar cualquier resumen XML faltante.
4. Capturar claro, oscuro y 320 px sin scroll horizontal.
5. Ejecutar beta SUNAT desde la PC de Wilmer: factura, boleta, nota de crédito, nota de débito, RA, RC y consulta de ticket.
6. ~~Confirmar licencia comercial de QuestPDF~~ **Resuelto**: se configura `LicenseType.Community` únicamente mientras la entidad legal usuaria sea elegible. Según la licencia oficial v3.0 (06 jul 2026), permite uso comercial a negocios con ingresos brutos anuales menores a USD 1,000,000; no aplica a entidades públicas ni compañías cotizadas. Si ZIARON deja de cumplir, comprar licencia Professional/Enterprise dentro del periodo de transición indicado por QuestPDF. Fuente: https://www.questpdf.com/license/community.html y https://www.questpdf.com/license/guide.html.

## Prompt para el agente revisor

```text
Trabajas en InvoiceSystemPE en las ramas feature/etapa-3 de API y UI. No hagas commit, push ni PR.

Revisa la implementación completa de la Etapa 3, sin asumir que está correcta. Lee primero:
1. InvoiceSystemPE-API/CLAUDE.md y InvoiceSystemPE-UI/CLAUDE.md.
2. InvoiceSystemPE-API/docs/ETAPA-3-CONTEXTO.md.
3. InvoiceSystemPE-API/docs/PENDIENTES.md, especialmente G8-G11.
4. InvoiceSystemPE-API/docs/ETAPA-3-VALIDACION.md.

Audita y valida: notas 07/08, RA/RC, Worker de tickets, caso 1033, PDF A4/ticket QR, UI de notas/anulación/lotes y Swagger. Ejecuta builds y pruebas. Confirma que los .cs no tienen salto final. No marques la etapa como terminada si falta evidencia.

Da un visto bueno solo si: XML de notas/RA/RC valida con XSD, pruebas API/UI están verdes, Swagger documenta todos los endpoints, UI se prueba en claro/oscuro/320 px sin scroll horizontal y quedan instrucciones concretas para la prueba beta SUNAT. Si encuentras problemas, corrígelos en el working tree y documenta cada hallazgo en PENDIENTES.md.
```
