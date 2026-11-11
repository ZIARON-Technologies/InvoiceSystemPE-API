# Modelo de datos (Etapa 0)

> **Estado: APROBADO (11 nov 2026) e implementado.** Entidades en `Domain/Entities`, configuración de
> EF Core en `Infrastructure/DataAccess/EFCore` y migración `ModeloInicial`. La base de datos se crea
> desde cero con esa migración (21 tablas); no existe ninguna base previa.
> Contexto del producto: `ziaron-foundation/13-billing/PLAN-FACTURACION.md` (secciones 4 y 6).

## 1. Vista general

```mermaid
erDiagram
    PLAN ||--o{ SUSCRIPCION : define
    CUENTA ||--o{ SUSCRIPCION : tiene
    CUENTA ||--o{ EMPRESA : agrupa
    CUENTA ||--o{ CUENTA_USUARIO : "la administran"
    CUENTA ||--o{ API_KEY : emite
    USUARIO ||--o{ CUENTA_USUARIO : ""
    USUARIO ||--o{ EMPRESA_USUARIO : "rol por empresa"
    EMPRESA ||--o{ EMPRESA_USUARIO : ""
    EMPRESA ||--|| EMPRESA_CREDENCIAL : "referencias a Key Vault"
    EMPRESA ||--o{ SERIE : numera
    EMPRESA ||--o{ CLIENTE : registra
    EMPRESA ||--o{ PRODUCTO : vende
    EMPRESA ||--o{ COMPROBANTE : emite
    COMPROBANTE ||--|{ COMPROBANTE_ITEM : contiene
    COMPROBANTE ||--o{ COMPROBANTE_CUOTA : "pago a crédito"
    COMPROBANTE ||--o{ COMPROBANTE : "nota que modifica a"
    COMPROBANTE ||--o{ ENVIO_SUNAT : "intentos de envío"
    EMPRESA ||--o{ RESUMEN_DIARIO : envía
    RESUMEN_DIARIO ||--|{ RESUMEN_DIARIO_DETALLE : incluye
    EMPRESA ||--o{ COMUNICACION_BAJA : envía
    COMUNICACION_BAJA ||--|{ COMUNICACION_BAJA_DETALLE : incluye
```

Tres grupos de tablas:

| Grupo | Tablas | A quién pertenecen |
|---|---|---|
| **Plataforma** | Plan, Cuenta, Suscripcion, Usuario, CuentaUsuario, ApiKey, Auditoria | A ZIARON / a la cuenta |
| **Empresa** | Empresa, EmpresaCredencial, EmpresaUsuario, Serie, Cliente, Producto | A cada empresa (RUC emisor) |
| **Emisión** | Comprobante, ComprobanteItem, ComprobanteCuota, ResumenDiario (+Detalle), ComunicacionBaja (+Detalle), EnvioSunat | A cada empresa |

## 2. Decisiones de diseño (aprobadas)

| # | Decisión | Propuesta | Por qué |
|---|---|---|---|
| D1 | Nombres | En **español** y con sufijo `Entity`, como en peajes (`EmpresaEntity`, `ComprobanteEntity`). Tablas en singular, sin sufijo. | Son términos de SUNAT; traducirlos ("Voucher", "Receipt") confunde. |
| D2 | Claves primarias | **Identity**: `smallint` en configuración (Plan), `int` en maestras (Cuenta, Empresa, Usuario, Serie, Cliente, Producto…) y `bigint` en las de mucho movimiento (Comprobante, ítems, envíos, auditoría). Además, columna **`IdPublico`** (Guid, única) en Cuenta, Usuario, Empresa, Cliente, Producto y Comprobante. | Identity es lo más simple y rápido en SQL Server. La API pública solo muestra `IdPublico`, así nadie deduce cuántos comprobantes hay ni prueba con el ID siguiente. |
| D3 | Notas de crédito y débito | En la **misma tabla** `Comprobante` (tipos 07 y 08), con los campos del documento que modifican. | Tienen la misma estructura (cliente, ítems, totales, envío, CDR). Una sola tabla simplifica listados, reportes y el envío. |
| D4 | Datos del cliente en el comprobante | Se **copian** al comprobante (tipo y número de documento, nombre, dirección) además de guardar `ClienteId`. | El comprobante es un documento legal: no puede cambiar si luego editan al cliente. Lo mismo con los ítems y el producto. |
| D5 | Catálogos SUNAT | **En tablas maestras** (decisión del 11 nov 2026, reemplaza la anterior de tenerlos en código). **Pendiente de implementar** cuando haya base de datos: ver sección 10. Mientras tanto se leen del archivo de datos incrustado en `Common`. | Si SUNAT agrega o cambia un código, se actualiza la tabla sin modificar ni desplegar el código. |
| D6 | Secretos | `EmpresaCredencial` guarda **solo el nombre del secreto** en Key Vault, nunca el certificado, su contraseña ni la clave SOL. | Regla de seguridad del proyecto. |
| D7 | Aislamiento entre empresas | Toda tabla de los grupos Empresa y Emisión lleva `EmpresaId` y un **filtro global** de EF Core. | Un error de programación no puede mostrar datos de otra empresa. |
| D8 | Usuario ↔ cuenta | `CuentaUsuario` indica quién **administra la cuenta** (plan, empresas, API keys). El acceso a cada empresa va aparte en `EmpresaUsuario` con su rol. | Un contador puede ser invitado a empresas de **otras cuentas** sin administrar esas cuentas. |
| D9 | Envío de boletas | El modelo soporta las dos vías: **envío individual** y **resumen diario**. Cuál se usa se decide en la Etapa 2 con la documentación vigente. | Evita rehacer el modelo. |
| D10 | Borrado | **Nunca** se borran comprobantes. Cliente y Producto se desactivan (`Activo = false`). | Obligación de conservar lo emitido. |

## 3. Convenciones para todas las tablas

- `Id` identity (`smallint`, `int` o `bigint` según la tabla, ver D2). Las relaciones usan siempre el `Id` interno; `IdPublico` es solo para la API.
- Auditoría básica: `CreadoEl`, `CreadoPor`, `ModificadoEl`, `ModificadoPor` (fechas en **UTC**; las completa `AppDbContext` al guardar).
- La **fecha de emisión** del comprobante se guarda como fecha y hora **de Perú** (es la que va en el XML).
- Importes totales: `decimal(18,2)`. Cantidades y valores unitarios: `decimal(18,10)` (SUNAT admite hasta 10 decimales; se confirma con la guía del XML).
- `RowVersion` en `Serie` y `Comprobante` para evitar que dos procesos modifiquen lo mismo a la vez.
- Los códigos de catálogo se guardan con el **código SUNAT** tal cual (`"01"`, `"PEN"`, `"10"`).

## 4. Grupo Plataforma

### Plan
| Campo | Tipo | Nota |
|---|---|---|
| Codigo | varchar(20), único | `EMPRENDEDOR`, `NEGOCIO`, `API`, `CONTADOR`, `DEMO` |
| Nombre | nvarchar(60) | |
| MaxEmpresas, MaxUsuarios, MaxComprobantesMes | int, null = sin límite | Lo que cambia entre planes |
| PermiteApi | bit | |
| Activo | bit | |

Los precios no van aquí todavía (se definen después; el cobro automático es de 2027).

### Cuenta
| Campo | Tipo | Nota |
|---|---|---|
| Nombre | nvarchar(150) | "Estudio Contable Pérez" |
| CorreoContacto | nvarchar(254) | |
| Telefono | varchar(20), null | |
| EsDemo | bit | La cuenta de la demo sin registro |
| Activo | bit | |

### Suscripcion
| Campo | Tipo | Nota |
|---|---|---|
| CuentaId, PlanId | FK | |
| Estado | tinyint | `Prueba`, `Activa`, `Vencida` (solo lectura), `Cancelada` |
| FechaInicio, FechaFin | datetime2 | |
| FinPrueba | datetime2, null | |
| LimitePruebaComprobantes | int, null | |

Una cuenta tiene **una suscripción vigente**; las anteriores quedan como historial.

### Usuario
| Campo | Tipo | Nota |
|---|---|---|
| Correo | nvarchar(254), único | Es el inicio de sesión |
| Nombres, Apellidos | nvarchar(80) | |
| PasswordHash | nvarchar(200) | Hash con sal (nunca la contraseña) |
| CorreoConfirmado | bit | |
| IntentosFallidos, BloqueadoHasta | int, datetime2 null | Protección contra fuerza bruta |
| UltimoAcceso | datetime2, null | |
| Activo | bit | |

### CuentaUsuario
`CuentaId`, `UsuarioId` (únicos juntos), `EsPropietario` (bit). Quién puede administrar la cuenta.

### ApiKey
| Campo | Tipo | Nota |
|---|---|---|
| CuentaId | FK | |
| EmpresaId | FK, null | null = sirve para todas las empresas de la cuenta |
| Nombre | nvarchar(80) | "Sistema de ventas tienda 1" |
| Prefijo | varchar(12) | Parte visible para identificarla (`isk_live_ab12`) |
| HashClave | varchar(100), único | Solo el hash; la clave completa se muestra una única vez |
| Ambiente | tinyint | `Prueba` (sandbox) o `Produccion` |
| Expira, UltimoUso | datetime2, null | |
| Revocada | bit | |

### Auditoria
`CuentaId`, `EmpresaId` (null), `UsuarioId` (null), `ApiKeyId` (null), `Accion`, `Entidad`, `EntidadId`,
`Detalle` (JSON), `Ip`, `Fecha`. Solo se inserta; no se edita ni se borra.

## 5. Grupo Empresa

### Empresa
| Campo | Tipo | Nota |
|---|---|---|
| CuentaId | FK | |
| Ruc | char(11) | Único por cuenta |
| RazonSocial | nvarchar(200) | |
| NombreComercial | nvarchar(200), null | |
| Direccion, Urbanizacion, Departamento, Provincia, Distrito | nvarchar | Domicilio fiscal |
| Ubigeo | char(6) | |
| CodigoEstablecimiento | char(4) | `0000` = domicilio fiscal |
| Correo, Telefono, SitioWeb | null | Salen en el PDF |
| LogoRuta | nvarchar(300), null | Ruta en el almacenamiento |
| Ambiente | tinyint | `Beta` o `Produccion` |
| ModoEnvio | tinyint | `Sunat` u `Ose` |
| FormatoImpresion | tinyint | `A4` o `Ticket80` (predeterminado) |
| ConfiguracionCompleta | bit | Para la configuración guiada |
| Activo | bit | |

### EmpresaCredencial (1 a 1 con Empresa)
| Campo | Tipo | Nota |
|---|---|---|
| UsuarioSol | varchar(20), null | Solo el nombre de usuario (no es secreto por sí solo) |
| SecretoClaveSol | varchar(150), null | **Nombre** del secreto en Key Vault |
| SecretoCertificado | varchar(150), null | **Nombre** del secreto en Key Vault (.pfx y su contraseña) |
| CertificadoVence | datetime2, null | Para la alerta "certificado por vencer" |
| CertificadoTitular | nvarchar(200), null | |
| OseUrl | nvarchar(300), null | Si usa OSE |

### EmpresaUsuario
`EmpresaId`, `UsuarioId` (únicos juntos), `Rol` (`Administrador`, `Emisor`, `SoloLectura`), `Activo`.

### Serie
| Campo | Tipo | Nota |
|---|---|---|
| EmpresaId | FK | |
| TipoDocumento | char(2) | `01` factura, `03` boleta, `07` nota de crédito, `08` nota de débito |
| Codigo | char(4) | `F001`, `B001`, `FC01`, `BC01`… |
| UltimoNumero | int | El siguiente comprobante usa `UltimoNumero + 1` |
| Activo | bit | |

Único: (`EmpresaId`, `TipoDocumento`, `Codigo`). El número se asigna dentro de una transacción con
bloqueo, para que **nunca se repita ni se salte** un correlativo.

### Cliente
`EmpresaId`, `TipoDocumentoIdentidad` (catálogo 06: `1` DNI, `6` RUC, `0` sin documento…),
`NumeroDocumento`, `Nombre` (razón social o nombres), `Direccion`, `Correo`, `Telefono`, `Activo`.
Único: (`EmpresaId`, `TipoDocumentoIdentidad`, `NumeroDocumento`).

### Producto
| Campo | Tipo | Nota |
|---|---|---|
| EmpresaId | FK | |
| Codigo | varchar(30) | Código interno; único por empresa |
| Descripcion | nvarchar(500) | |
| UnidadMedida | varchar(3) | Catálogo 03 (`NIU` unidad, `ZZ` servicio) |
| PrecioUnitario | decimal(18,10) | **Con IGV** (como lo piensa el usuario) |
| Moneda | char(3) | `PEN` / `USD` |
| TipoAfectacionIgv | char(2) | Catálogo 07 (`10` gravado, `20` exonerado, `30` inafecto…) |
| AfectoIcbper | bit | Impuesto a las bolsas plásticas |
| CodigoProductoSunat | varchar(8), null | Catálogo 25 (opcional) |
| Activo | bit | |

## 6. Grupo Emisión

### Comprobante
| Campo | Tipo | Nota |
|---|---|---|
| EmpresaId | FK | |
| TipoDocumento | char(2) | `01`, `03`, `07`, `08` |
| Serie | char(4) | |
| Numero | int | Único: (`EmpresaId`, `TipoDocumento`, `Serie`, `Numero`) |
| FechaEmision | datetime2 | Fecha y hora de Perú |
| FechaVencimiento | date, null | |
| Moneda | char(3) | |
| TipoCambio | decimal(9,3), null | Si es USD |
| TipoOperacion | char(4) | Catálogo 51 (`0101` venta interna) |
| ClienteId | FK, null | |
| ClienteTipoDocumento, ClienteNumeroDocumento, ClienteNombre, ClienteDireccion, ClienteCorreo | | Copia del cliente (D4) |
| TotalGravado, TotalExonerado, TotalInafecto, TotalGratuito, TotalExportacion | decimal(18,2) | |
| TotalDescuentos, DescuentoGlobal | decimal(18,2) | |
| TotalIgv, TotalIcbper, TotalImpuestos | decimal(18,2) | |
| PorcentajeIgv | decimal(5,2) | El vigente al emitir (18.00) |
| Total | decimal(18,2) | Importe total |
| MontoEnLetras | nvarchar(300) | |
| FormaPago | tinyint | `Contado` / `Credito` |
| Observaciones | nvarchar(500), null | |
| DocumentoModificadoId | FK a Comprobante, null | Solo notas |
| DocModificadoTipo, DocModificadoSerie, DocModificadoNumero | null | Copia, por si el original no está en el sistema |
| MotivoCodigo, MotivoDescripcion | char(2), nvarchar(250), null | Catálogo 09 (crédito) / 10 (débito) |
| Estado | tinyint | Ver abajo |
| CodigoHash | varchar(60), null | Resumen de la firma (va en el PDF y el QR) |
| RutaXml, RutaCdr, RutaPdf | nvarchar(300), null | Archivos en el almacenamiento, no en la base de datos |
| SunatCodigo, SunatMensaje | varchar(10), nvarchar(1000), null | Respuesta de SUNAT |
| SunatObservaciones | nvarchar(max), null | JSON |
| FechaEnvio, FechaRespuesta | datetime2, null | |
| IntentosEnvio, ProximoIntento | int, datetime2 null | Reintentos automáticos |
| Origen | tinyint | `Panel` / `Api` |
| ApiKeyId | FK, null | |
| ClaveIdempotencia | varchar(80), null | Único por empresa: si la API recibe dos veces el mismo pedido, no duplica |

**Estados del comprobante**

```
Borrador → Generado → PendienteEnvio → Enviado → Aceptado
                                              ├→ AceptadoConObservaciones
                                              ├→ Rechazado
                                              └→ ErrorEnvio (se reintenta)
Aceptado → Anulado (comunicación de baja o resumen aceptado)
```

En el panel se muestran como semáforo: verde (aceptado), ámbar (pendiente / con observaciones), rojo (rechazado).

### ComprobanteItem
| Campo | Tipo | Nota |
|---|---|---|
| ComprobanteId | FK | |
| Orden | int | |
| ProductoId | FK, null | |
| Codigo, Descripcion, UnidadMedida, CodigoProductoSunat | | Copia del producto |
| Cantidad | decimal(18,10) | |
| ValorUnitario | decimal(18,10) | Sin IGV |
| PrecioUnitario | decimal(18,10) | Con IGV |
| TipoAfectacionIgv | char(2) | |
| PorcentajeIgv | decimal(5,2) | |
| Descuento | decimal(18,2) | |
| ValorVenta | decimal(18,2) | Base del ítem |
| Igv, Icbper | decimal(18,2) | |
| Total | decimal(18,2) | |

### ComprobanteCuota
`ComprobanteId`, `Numero`, `Monto`, `FechaVencimiento`. Solo cuando la forma de pago es crédito.

### ResumenDiario y ResumenDiarioDetalle
- **ResumenDiario:** `EmpresaId`, `Identificador` (`RC-AAAAMMDD-n`), `FechaReferencia` (día de las boletas),
  `FechaGeneracion`, `Ticket`, `Estado`, `SunatCodigo`, `SunatMensaje`, `RutaXml`, `RutaCdr`, `IntentosConsulta`.
- **ResumenDiarioDetalle:** `ResumenDiarioId`, `ComprobanteId`, `Condicion` (`1` adicionar, `2` modificar, `3` anular).

### ComunicacionBaja y ComunicacionBajaDetalle
- **ComunicacionBaja:** igual que el resumen, con identificador `RA-AAAAMMDD-n`.
- **ComunicacionBajaDetalle:** `ComunicacionBajaId`, `ComprobanteId`, `Motivo` (nvarchar(100)).

### EnvioSunat (bitácora de intentos)
`EmpresaId`, `ComprobanteId` / `ResumenDiarioId` / `ComunicacionBajaId` (uno de los tres), `Operacion`
(`sendBill`, `sendSummary`, `getStatus`), `Fecha`, `Exitoso`, `Codigo`, `Mensaje`, `DuracionMs`.
Sirve para diagnosticar y para explicar al cliente qué pasó.

## 7. Índices principales

- `Comprobante`: único (`EmpresaId`, `TipoDocumento`, `Serie`, `Numero`); (`EmpresaId`, `FechaEmision`);
  (`EmpresaId`, `Estado`); (`Estado`, `ProximoIntento`) para el Worker; único filtrado (`EmpresaId`, `ClaveIdempotencia`).
- `Cliente`: (`EmpresaId`, `NumeroDocumento`). `Producto`: (`EmpresaId`, `Codigo`).
- `Empresa`: único (`CuentaId`, `Ruc`). `Usuario`: único (`Correo`). `ApiKey`: único (`HashClave`).

## 8. Fuera del MVP (no se modela todavía)

Guías de remisión, retenciones y percepciones, detracciones, anticipos, exportación, varios
establecimientos por empresa, webhooks, facturas recurrentes, pagos de la suscripción.
El modelo no los impide: se agregan como tablas o campos nuevos.

## 9. Crear o actualizar la base de datos

```bash
dotnet tool restore                      # instala dotnet-ef (versión fijada en dotnet-tools.json)

# Cadena de conexión local (queda fuera del repo)
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;Database=InvoiceSystemPE;..." --project InvoiceSystemPE.WebAPI

# Crear las tablas
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI

# Cuando cambie el modelo: nueva migración
dotnet ef migrations add NombreDelCambio --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI --output-dir DataAccess/EFCore/Migrations
```

La prueba `ModeloDatosTests.Las_migraciones_estan_al_dia_con_el_modelo` falla si se cambia una entidad
y no se crea la migración.

## 10. Pendiente: catálogos SUNAT en tablas maestras

Decisión del 11 nov 2026: los catálogos no deben quedar en el código ni en memoria como fuente
principal. Se migran a tablas cuando exista la base de datos (antes del panel, Etapa 5 a más tardar).

| Tabla | Contenido |
|---|---|
| `Catalogo` | Número y nombre de cada catálogo del Anexo 8 |
| `CatalogoItem` | Código, descripción, columnas adicionales, `VigenteDesde`, `VigenteHasta`, `Activo` |
| `ProductoSunat` | Catálogo 25: código de 8 dígitos y descripción (~52 800 filas), con índice para búsqueda |

- Son tablas **globales** (no llevan `EmpresaId`): las comparten todas las empresas.
- Carga inicial con los mismos datos que hoy genera `tools/catalogos/generar_catalogos.py`.
- La aplicación las lee con **caché en memoria** (cambian muy poco) y un modo de refrescar la caché.
- Desde la Etapa 1 la lógica consulta los catálogos a través de una **interfaz**, para que pasar del
  archivo a la tabla no obligue a tocar el resto del código.
- Lo que sí queda en código: las **constantes** de los códigos de los que depende la lógica
  (`TipoDocumento.Factura = "01"`, `TipoAfectacionIgv.Gravado = "10"`…). El cálculo del IGV necesita
  saber qué significa cada código; eso no se resuelve con una tabla.
