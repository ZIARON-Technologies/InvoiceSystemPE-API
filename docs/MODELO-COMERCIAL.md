# Modelo comercial y cotizaciones

Última actualización: 17 nov 2026.

## Decisión de diseño

La suscripción pertenece a la **cuenta cliente**, no a una empresa concreta. Una cuenta puede administrar una
o varias empresas y cada empresa conserva sus usuarios, comprobantes y datos aislados. Los límites que se
aplican a la cuenta se calculan a partir del plan base, los complementos activos y las condiciones de un
contrato personalizado.

El período de prueba permite hasta tres empresas, no permite API pública y solo sirve para conocer la operación del panel. El
plan Básico está orientado a una empresa que emite directamente desde la web. API pública, empresas
adicionales, usuarios adicionales y capacidad de emisión se ofrecen como complementos o dentro de un plan
superior. Así un cliente que necesita dos empresas pequeñas no queda obligado a contratar capacidades que no
usará.

El plan pertenece a la cuenta dueña de cada empresa. Las personas invitadas a una o varias de sus empresas heredan
ese plan y sus límites; no requieren un plan propio para operar en ellas. Cada persona distinta con acceso sin baja
lógica consume un solo cupo de usuarios de la cuenta, aunque tenga acceso a varias de sus empresas.

Los precios, beneficios, límites, vigencias y descuentos son datos administrables; nunca deben estar
hardcodeados en la API ni en el frontend. El catálogo actual de planes y beneficios ya se lee desde la base de
datos. Los precios mensual y anual se muestran como catálogo, pero todavía no se cobran ni renuevan de forma
automática.

## Capacidades actuales del catálogo

| Plan | Empresas | Usuarios | API pública | Emisión mensual | Precio referencial |
|---|---:|---:|---|---:|---|
| Período de prueba | 3 | 2 | No | 100 durante 30 días | S/ 0 |
| Básico | 1 | 2 | No | 1 000 | S/ 39 mensual / S/ 390 anual |
| Pro API | 1 | 5 | Sí | 1 500 | S/ 59 mensual / S/ 590 anual |
| Multiempresa | Hasta 5 | 15 | Sí | 5 000 | S/ 149 mensual / S/ 1 490 anual |

El precio anual corresponde a diez mensualidades. Debe mostrarse como descuento de dos meses, no como una
garantía de precio perpetuo. Los importes son configurables antes de producción y deben revisarse junto con
costos de SUNAT/OSE, almacenamiento, soporte, pasarela y tributación.

## Modelo que se implementará con pagos y CRM

No se agregan todavía tablas financieras incompletas ni una pantalla expuesta a clientes. Al habilitar pagos
reales, la migración debe incorporar estas responsabilidades separadas:

```text
Plan ─┬─ PlanBeneficio
      └─ ComplementoPlan
Cuenta ─ Suscripcion ─┬─ SuscripcionComplemento
                      ├─ DescuentoAplicado
                      └─ ContratoComercial
Promocion ─ Cupon ─ CanjeCupon
Cotizacion ─ CotizacionDetalle ─ ContratoComercial
Referido ─ CreditoSuscripcion
```

- **ComplementoPlan:** empresa, usuario, capacidad de emisión, API pública, soporte o migración; tiene
  precio mensual/anual y límites propios.
- **Suscripción:** conserva el plan base, ciclo de cobro, vigencia, estado y moneda.
- **ContratoComercial:** condiciones negociadas para una cuenta concreta (por ejemplo, un estudio contable
  con cien empresas); guarda límites, precio, vigencia, aprobador y motivo. No se usa “ilimitado”: se pacta
  una capacidad explícita y revisable.
- **Promoción/Cupón:** porcentaje o monto fijo, alcance, fechas, máximo de canjes, número de ciclos o una
  vigencia indefinida autorizada. Cada canje queda inmutable y auditado.
- **CréditoSuscripción:** meses o importes regalados por soporte, migración o referido; se consume contra
  una factura, sin alterar el precio histórico del plan.
- **Cotización:** borrador, enviada, aceptada, vencida o cancelada. Al aprobarla genera un contrato, nunca
  modifica en silencio el plan global.

El límite efectivo se calcula en un único servicio de dominio:

```text
plan base + complementos activos + contrato vigente + créditos/promociones aplicables
```

Una promoción no puede acumularse con otra salvo que una regla explícita lo permita. Las decisiones de
descuento, excepción y reversión deben registrar operador interno, fecha, motivo y evidencia comercial.

## Seguridad y panel interno

Los permisos `empresa.editar` o `seguridad.administrar` administran una **empresa del cliente**; no autorizan
planes globales, descuentos, cupones, cotizaciones ni catálogos SUNAT. Antes de crear el panel interno se debe
modelar una identidad de operador de plataforma separada de `EmpresaUsuario`, con MFA, auditoría inmutable y
autorización por rol interno (soporte, comercial, finanzas y administrador de plataforma).

Las operaciones sensibles deben exigir confirmación reforzada, registrar el antes/después y ser idempotentes.
Los webhooks de pago se validarán por firma y se procesarán de forma idempotente; el navegador nunca podrá
marcar una suscripción como pagada.

## Fuera de la etapa 5

- Pasarela de pago, Yape/Plin/PagoEfectivo, comprobantes de pago y renovación automática.
- Panel interno de plataforma, CRM, cotizaciones, cupones, referidos y contratos personalizados.
- Acciones comerciales para regalar meses, aplicar descuentos o habilitar complementos.

Se diseñan aquí para que las siguientes etapas no tengan que rehacer la relación Cuenta → Suscripción, pero
se implementan juntas con su seguridad, auditoría, pagos y pruebas de concurrencia.
