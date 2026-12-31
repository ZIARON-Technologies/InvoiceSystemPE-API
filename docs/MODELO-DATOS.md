# Modelo de datos (Etapa 0)

> **Estado: APROBADO (11 nov 2026) e implementado.** Entidades en `Domain/Entities`, configuración de
> EF Core en `Infrastructure/DataAccess/EFCore` y una sola migración `InitialModel`. La base `InvoiceSystemPE`
> se crea desde cero con esa migración (**68 tablas**, nombres en inglés por esquema e intercalación
> `Latin1_General_100_CI_AS_SC_UTF8`); no existe ninguna base previa.
> Ejecutadas y verificadas en SQL Server local el 11 nov 2026.
> Contexto del producto: `ziaron-foundation/03-products/invoice-system/PLAN-FACTURACION.md` (secciones 4 y 6).

## 1. Vista general

```mermaid
erDiagram
    SUBSCRIPTION_PLAN ||--o{ SUBSCRIPTION : define
    ACCOUNT ||--o{ SUBSCRIPTION : tiene
    ACCOUNT ||--o{ COMPANY : agrupa
    ACCOUNT ||--o{ ACCOUNT_USER : "la administran"
    ACCOUNT ||--o{ API_KEY : emite
    APP_USER ||--o{ ACCOUNT_USER : ""
    APP_USER ||--o{ COMPANY_USER : "rol por empresa"
    APP_USER ||--o{ REFRESH_TOKEN : "sesiones abiertas"
    APP_USER ||--o{ MFA_RECOVERY_CODE : "recupera MFA"
    APP_USER ||--o{ MFA_CHALLENGE : "valida segundo factor"
    ACCOUNT ||--o{ ROLE : define
    ROLE ||--o{ ROLE_PERMISSION : incluye
    ROLE ||--o{ COMPANY_USER : "asignado en"
    COMPANY ||--o{ COMPANY_USER : ""
    COMPANY ||--|| COMPANY_CREDENTIAL : "nombres de secretos cifrados"
    COMPANY ||--o{ DOCUMENT_SERIES : numera
    COMPANY ||--o{ CUSTOMER : registra
    COMPANY ||--o{ PRODUCT : vende
    COMPANY ||--o{ DOCUMENT : emite
    DOCUMENT ||--|{ DOCUMENT_LINE : contiene
    DOCUMENT ||--o{ DOCUMENT_INSTALLMENT : "pago a crédito"
    DOCUMENT ||--o{ DOCUMENT : "nota que modifica a"
    DOCUMENT ||--o{ SUNAT_SUBMISSION : "intentos de envío"
    COMPANY ||--o{ DAILY_SUMMARY : envía
    DAILY_SUMMARY ||--|{ DAILY_SUMMARY_LINE : incluye
    COMPANY ||--o{ VOIDING_COMMUNICATION : envía
    VOIDING_COMMUNICATION ||--|{ VOIDING_COMMUNICATION_LINE : incluye
```

Tres grupos de tablas:

| Grupo | Tablas | A quién pertenecen |
|---|---|---|
| **Plataforma** | SubscriptionPlan, Account, Subscription, AppUser, AccountUser, RefreshToken, Role, RolePermission, ApiKey, AuditLog, MfaRecoveryCode, MfaChallenge, VerificationCode | A ZIARON / a la cuenta |
| **Catálogos SUNAT** | SunatCatalog, SunatCatalogItem, SunatProduct, Ubigeo | Globales (sección 10) |
| **Empresa** | Company, CompanyCredential, CompanyUser, DocumentSeries, Customer, Product | A cada empresa (RUC emisor) |
| **Emisión** | Document, DocumentLine, DocumentInstallment, DailySummary (+Detalle), VoidingCommunication (+Detalle), SunatSubmission | A cada empresa |

## 2. Decisiones de diseño (aprobadas)

| # | Decisión | Propuesta | Por qué |
|---|---|---|---|
| D1 | Nombres | **Actualizada (decisiones 28 y 30 de ziaron-foundation):** entidades, tablas y columnas en **inglés**, sin sufijo (`Company`, `Document`; la base común es `AuditableEntity`). Tablas en singular y PascalCase dentro de un esquema por área (`Billing`, `Catalog`, `Security`, `Platform`, `Integration`, `Audit`; nunca `dbo`). Las restricciones e índices llevan su prefijo (`PK_`, `FK_`, `IX_`, `UX_`, `CK_`). | Un solo idioma en todo el código y la base. Los términos de SUNAT quedan en el glosario de foundation, así no se pierde su equivalencia. |
| D2 | Claves primarias | **Identity**: `smallint` en configuración (Plan), `int` en maestras (Cuenta, Empresa, Usuario, Serie, Cliente, Producto…) y `bigint` en las de mucho movimiento (Comprobante, ítems, envíos, auditoría). Además, columna **`PublicId`** (Guid, única) en Cuenta, Usuario, Empresa, Cliente, Producto y Comprobante. | Identity es lo más simple y rápido en SQL Server. La API pública solo muestra `PublicId`, así nadie deduce cuántos comprobantes hay ni prueba con el ID siguiente. |
| D3 | Notas de crédito y débito | En la **misma tabla** `Document` (tipos 07 y 08), con los campos del documento que modifican. | Tienen la misma estructura (cliente, ítems, totales, envío, CDR). Una sola tabla simplifica listados, reportes y el envío. |
| D4 | Datos del cliente en el comprobante | Se **copian** al comprobante (tipo y número de documento, nombre, dirección) además de guardar `CustomerId`. | El comprobante es un documento legal: no puede cambiar si luego editan al cliente. Lo mismo con los ítems y el producto. |
| D5 | Catálogos SUNAT | **En tablas maestras** globales (`Catalog`, `SunatCatalogItem`, `SunatProduct`), leídas a través de `ISunatCatalogRepository` e `ISunatProductRepository`. Ver sección 10. | Si SUNAT agrega o cambia un código, se actualiza la tabla sin modificar ni desplegar el código. |
| D6 | Secretos | `CompanyCredential` guarda **solo el nombre de cada secreto**; el certificado, su contraseña y la clave SOL van en la tabla `Secret` **cifrados con Data Protection** (o en Key Vault con `Secrets:Store = KeyVault`). | Regla de seguridad del proyecto. Key Vault cobra por operación; con muchas empresas, la tabla cifrada es más barata y las llaves siguen fuera de la base. |
| D7 | Aislamiento entre empresas | Toda tabla de los grupos Empresa y Emisión lleva `CompanyId` y un **filtro global** de EF Core. | Un error de programación no puede mostrar datos de otra empresa. |
| D8 | Usuario ↔ cuenta | `AccountUser` indica quién **administra la cuenta** (plan, empresas, API keys). El acceso a cada empresa va aparte en `CompanyUser` con su rol. | Un contador puede ser invitado a empresas de **otras cuentas** sin administrar esas cuentas. |
| D9 | Envío de boletas | El modelo soporta las dos vías: **envío individual** y **resumen diario**. Cuál se usa se decide en la Etapa 2 con la documentación vigente. | Evita rehacer el modelo. |
| D10 | Borrado | **Nunca** se borran comprobantes. Cliente y Producto se desactivan (`Active = false`). | Obligación de conservar lo emitido. |
| D11 | Tipos de datos | Texto **siempre `varchar`/`char`** (convención `AreUnicode(false)` en `AppDbContext`; nunca `nvarchar`), fechas `datetime2`/`date`, importes `decimal(18,2)`, concurrencia `rowversion`. Nunca `text`, `ntext`, `image`, `datetime`, `smalldatetime` ni `money`. | Pedido del usuario. `text`, `ntext` e `image` están obsoletos en SQL Server; `datetime2` es más preciso que `datetime`; `money` redondea mal en cálculos. |

## 3. Convenciones para todas las tablas

- `Id` identity (`smallint`, `int` o `bigint` según la tabla, ver D2). Las relaciones usan siempre el `Id` interno; `PublicId` es solo para la API.
- Auditoría básica: `CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy` (fechas en **UTC**; las completa `AppDbContext` al guardar).
- La **fecha de emisión** del comprobante se guarda como fecha y hora **de Perú** (es la que va en el XML).
- Importes totales: `decimal(18,2)`. Cantidades y valores unitarios: `decimal(18,10)` (SUNAT admite hasta 10 decimales; se confirma con la guía del XML).
- `RowVersion` en `Series` y `Document` para evitar que dos procesos modifiquen lo mismo a la vez.
- Los códigos de catálogo se guardan con el **código SUNAT** tal cual (`"01"`, `"PEN"`, `"10"`).

## 4. Grupo Plataforma

### Platform.SubscriptionPlan
| Campo | Tipo | Nota |
|---|---|---|
| Code | varchar(20), único | `TRIAL`, `BASIC`, `PRO`, `MULTI` |
| Name | varchar(60) | |
| MaxCompanies, MaxUsers, MaxMonthlyDocuments | int, null = sin límite | Lo que cambia entre planes |
| AllowsApi | bit | |
| Active | bit | |

Los precios no van aquí todavía (se definen después; el cobro automático es de 2027).

### Platform.Account
| Campo | Tipo | Nota |
|---|---|---|
| Name | varchar(150) | "Estudio Contable Pérez" |
| ContactEmail | varchar(254) | |
| Phone | varchar(20), null | |
| Active | bit | |

### Platform.Subscription
| Campo | Tipo | Nota |
|---|---|---|
| AccountId, PlanId | FK | |
| Status | tinyint | `Test`, `Active`, `Expired` (solo lectura), `Canceled` |
| StartDate, EndDate | datetime2 | |
| TestEnd | datetime2, null | |
| DocumentTestLimit | int, null | |

Una cuenta tiene **una suscripción vigente**; las anteriores quedan como historial.

### Security.AppUser
| Campo | Tipo | Nota |
|---|---|---|
| Email | varchar(254), único | Es el inicio de sesión |
| Names, PaternalSurname, MaternalSurname | varchar(80) | Los tres obligatorios. `FullName` se arma en código (no es columna) |
| PasswordHash | varchar(200) | Hash con sal (nunca la contraseña) |
| EmailConfirmed | bit | |
| FailedAttempts, BlockedUntil | int, datetime2 null | Protección contra fuerza bruta |
| LastAccess | datetime2, null | |
| Active | bit | |
| PhoneVerified | bit | El celular se verificó con un código: sirve de respaldo del segundo paso. Se pierde al cambiar el celular |
| EmailSubmissions, EmailSubmissionsSince | int, datetime2 null | Límite de correos por cuenta y hora (`Email:SubmissionsPerHour`): enlaces y códigos enviados en la ventana actual |
| MfaEnabled | bit | Verificación en dos pasos (TOTP) activa |
| ProtectedTotpSecret, ProtectedPendingTotpSecret | varchar(1000), null | Semilla TOTP cifrada con Data Protection (nunca en claro); la pendiente vale hasta `PendingTotpExpiresAt` |
| PendingTotpExpiresAt | datetime2, null | Vencimiento del QR aún no confirmado |
| LastAcceptedTotpInterval | bigint, null | Impide reutilizar el mismo código de 30 s |

Al registrarse, cada usuario recibe su propia `Account` (de la que queda como propietario en `AccountUser`).
La contraseña se guarda con el hash de ASP.NET Core Identity (PBKDF2). Tras 5 intentos fallidos seguidos, el
acceso se bloquea 15 minutos (y luego más, de forma progresiva). `EmailConfirmed` pasa a verdadero con el enlace o
el código de confirmación.

### Platform.AccountUser
`AccountId`, `UserId` (únicos juntos), `IsOwner` (bit). Quién puede administrar la cuenta.

Modelo base `InitialModel`: `Phone` (varchar(20), null) y `MustChangePassword` (bit: entró con una
contraseña temporal que puso un administrador; hasta cambiarla, el token solo sirve para eso).

### Security.Role y Security.RolePermission
Perfiles de acceso **de cada cuenta**: definen lo que puede hacer un usuario en una empresa de esa cuenta.

| Campo | Tipo | Nota |
|---|---|---|
| AccountId | FK | |
| Name | varchar(60), único por cuenta | |
| Description | varchar(200), null | |
| IsAdmin | bit | Tiene todos los permisos (también los futuros); no se edita ni se elimina |
| IsPredefined | bit | Creado con la cuenta: Administrador, Vendedor, Supervisor, Contador, Solo lectura |

`RolePermission`: `RoleId` (se borra con el perfil) y `Permission` (varchar(50), código de
`Common/Security/Permissions.cs`: `customers.ver`, `documents.emitir`…). Único (`RoleId`, `Permission`).
Un perfil con usuarios no se puede eliminar.

### Security.RefreshToken
Una fila por sesión abierta en un navegador. El token viaja en una cookie HttpOnly; aquí solo queda su hash.

| Campo | Tipo | Nota |
|---|---|---|
| Id | bigint identity | |
| UserId | FK | |
| HashToken | char(64), único | SHA-256 en hexadecimal (nunca el token) |
| Expires | datetime2 | 7 días; cada renovación crea una fila nueva y revoca la anterior |
| RevokedAt | datetime2, null | Al renovar, cerrar sesión o detectar el reuso de un token ya renovado (se revocan todas) |
| Session | uniqueidentifier | Migración `UniqueSession`. Identifica la sesión: se conserva al renovar y al cambiar de empresa. Va en el token de acceso (claim `sid`) |
| RevocationReason | tinyint, null | Migración `UniqueSession`. `RevocationReason`: 1 renovación, 2 cierre de sesión, 3 otra sesión (sesión única), 4 cambio de contraseña, 5 seguridad (reuso de un token renovado) |
| CompanyId | FK, null | Empresa con la que se trabajaba en la sesión |
| Ip, Browser | varchar(45), varchar(300), null | Para revisar sesiones abiertas |

### Security.ApiKey
| Campo | Tipo | Nota |
|---|---|---|
| AccountId | FK | |
| CompanyId | FK, null | null = sirve para todas las empresas de la cuenta |
| Name | varchar(80) | "Sistema de ventas tienda 1" |
| Prefix | varchar(12) | Parte visible para identificarla (`isk_live_ab12`) |
| KeyHash | varchar(100), único | Solo el hash; la clave completa se muestra una única vez |
| Environment | tinyint | `Test` (sandbox) o `Production` |
| Expires, LastUsedAt | datetime2, null | |
| Revoked | bit | |

### Audit.AuditLog
`AccountId`, `CompanyId` (null), `UserId` (null), `ApiKeyId` (null), `Action`, `Entity`, `EntityId`,
`Detail` (JSON), `Ip`, `Date`. Solo se inserta; no se edita ni se borra.

### Seguridad de cuenta: Security.MfaChallenge, Security.MfaRecoveryCode y Security.VerificationCode
- **DesafioMfa:** segundo paso del inicio de sesión. `PublicId` (lo recibe el navegador), `UserId`, `Expires`
  (`Mfa:ChallengeMinutes`), `Attempts` (máximo `Mfa:ChallengeAttempts`), `ConsumedAt` y `SentPhoneCode` (ya se
  pidió el código de respaldo al celular: uno por desafío). No da acceso a nada por sí solo; al crear uno nuevo se
  borran los vencidos o usados del usuario.
- **CodigoRecuperacionMfa:** `UserId`, `CodeHash` (SHA-256 hex del código normalizado, varchar(64) único) y
  `UsedAt`. Los códigos (10 caracteres, ~50 bits) se muestran una sola vez; regenerarlos reemplaza todos.
- **CodigoVerificacion:** códigos cortos enviados por correo (recuperar la contraseña y confirmar el correo; el del
  celular lo genera y comprueba el proveedor de verificación). `Purpose` (tinyint), `CodeHash` (PBKDF2, varchar(200): son 6 dígitos y se
  protegen con un hash lento), `CreatedAt`, `Expires` (`Email:CodeValidityMinutes`), `Attempts` (máximo
  `Email:CodeAttempts`) y `ConsumedAt`. Pedir uno nuevo anula los anteriores. Índice (UsuarioId, Proposito,
  Expira).

## 5. Grupo Empresa

### Billing.Company
| Campo | Tipo | Nota |
|---|---|---|
| AccountId | FK | |
| Ruc | char(11) | Único por cuenta |
| LegalName | varchar(200) | |
| TradeName | varchar(200), null | |
| Address, Neighborhood, Department, Province, District | varchar(250), varchar(100), varchar(60) | Domicilio fiscal |
| Ubigeo | char(6) | |
| EstablishmentCode | char(4) | `0000` = domicilio fiscal |
| Email, Phone, WebSite | null | Salen en el PDF |
| LogoPath | varchar(300), null | Ruta en el almacenamiento |
| Environment | tinyint | `Beta` o `Production` |
| SubmissionMode | tinyint | `Sunat` u `Ose` |
| PrintFormat | tinyint | `A4` o `Ticket80` (predeterminado) |
| CompleteSettings | bit | Para la configuración guiada |
| DetractionAccount | varchar(30), null | Cuenta del Banco de la Nación; se propone en las facturas con detracción (Etapa 8) |
| Active | bit | |

### Billing.CompanyCredential (1 a 1 con Billing.Company)
| Campo | Tipo | Nota |
|---|---|---|
| SolUser | varchar(20), null | Solo el nombre de usuario (no es secreto por sí solo) |
| SolPasswordSecret | varchar(150), null | **Nombre** del secreto (tabla `Secret`) |
| CertificateSecret | varchar(150), null | **Nombre** del secreto con el .pfx; su contraseña, el mismo nombre con `-password` |
| CertificateExpiresAt | datetime2, null | Para la alerta "certificado por vencer" |
| HolderCertificate | varchar(200), null | |
| OseUrl | varchar(300), null | Si usa OSE |

### Security.Secret
Valores secretos de las empresas (clave SOL, .pfx en Base64 y su contraseña), **cifrados con Data Protection**; la
base nunca tiene el valor legible y sin las llaves (fuera de la base) un respaldo robado no sirve.

| Campo | Tipo | Nota |
|---|---|---|
| Id | int identity | |
| Name | varchar(150), único | El nombre que guarda `CompanyCredential` |
| EncryptedValue | varbinary(max) | Cifrado con el propósito `InvoiceSystemPE.Secrets.v1` + el nombre |

### Security.CompanyUser
`CompanyId`, `UserId` (únicos juntos), `RoleId` (perfil de la cuenta dueña de la empresa; reemplazó a la
columna `Rol`, que pasó cada rol al perfil del mismo nombre), `Active`,
`LastUsedAt` (datetime2, null): el selector de empresa del panel muestra primero
las usadas más recientemente y al iniciar sesión se entra con la última. `VoidedAt` (datetime2, null): **baja
lógica** al quitar el acceso; la fila se conserva (historial y auditoría) pero no aparece en el selector, el panel
ni los reportes. Volver a dar el acceso la reactiva.

### Billing.DocumentSeries
| Campo | Tipo | Nota |
|---|---|---|
| CompanyId | FK | |
| DocumentType | char(2) | `01` factura, `03` boleta, `07` nota de crédito, `08` nota de débito |
| Code | char(4) | `F001`, `B001`, `FC01`, `BC01`… |
| LastNumber | int | El siguiente comprobante usa `LastNumber + 1` |
| Active | bit | |

Único: (`CompanyId`, `DocumentType`, `Code`). El número se asigna dentro de una transacción con
bloqueo, para que **nunca se repita ni se salte** un correlativo.

### Billing.Customer
`CompanyId`, `IdentityDocumentType` (catálogo 06: `1` DNI, `6` RUC, `0` sin documento…),
`DocumentNumber`, `Name` (razón social o nombres), `Address`, `Email`, `Phone`, `Active`.
Único: (`CompanyId`, `IdentityDocumentType`, `DocumentNumber`).

### Billing.Product
| Campo | Tipo | Nota |
|---|---|---|
| CompanyId | FK | |
| Code | varchar(30) | Código interno; único por empresa |
| Description | varchar(500) | |
| UnitOfMeasure | varchar(3) | Catálogo 03 (`NIU` unidad, `ZZ` servicio) |
| UnitPrice | decimal(18,10) | **Con IGV** (como lo piensa el usuario) |
| Currency | char(3) | `PEN` / `USD` |
| IgvAffectationType | char(2) | Catálogo 07 (`10` gravado, `20` exonerado, `30` inafecto…) |
| IcbperTaxable | bit | Impuesto a las bolsas plásticas |
| SunatProductCode | varchar(8), null | Catálogo 25 (opcional) |
| Active | bit | |

## 6. Grupo Emisión

### Billing.Document
| Campo | Tipo | Nota |
|---|---|---|
| CompanyId | FK | |
| DocumentType | char(2) | `01`, `03`, `07`, `08` |
| Series | char(4) | |
| Number | int | Único: (`CompanyId`, `DocumentType`, `Series`, `Number`) |
| IssueDate | datetime2 | Fecha y hora de Perú |
| DueDate | date, null | |
| Currency | char(3) | |
| ExchangeRate | decimal(9,3), null | Si es USD |
| OperationType | char(4) | Catálogo 51 (`0101` venta interna) |
| CustomerId | FK, null | |
| CustomerDocumentType, CustomerDocumentNumber, CustomerName, CustomerAddress, CustomerEmail | | Copia del cliente (D4) |
| TaxableTotal, ExemptTotal, NontaxableTotal, FreeTotal, ExportTotal | decimal(18,2) | |
| DiscountsTotal, GlobalDiscount | decimal(18,2) | |
| TotalIgv, TotalIcbper, TaxesTotal | decimal(18,2) | |
| IgvPercentage | decimal(5,2) | El vigente al emitir (18.00) |
| Total | decimal(18,2) | Importe total |
| AmountInWords | varchar(300) | |
| PaymentTerms | tinyint | `Contado` / `Credito` |
| Observations | varchar(500), null | |
| ModifiedDocumentId | FK a Comprobante, null | Solo notas |
| ModifiedDocumentType, ModifiedDocumentSeries, ModifiedDocumentNumber | null | Copia, por si el original no está en el sistema |
| ReasonCode, DescriptionReason | char(2), varchar(250), null | Catálogo 09 (crédito) / 10 (débito) |
| Status | tinyint | Ver abajo |
| HashCode | varchar(100), null | Resumen de la firma (`ds:DigestValue` en Base64; va en el PDF y el QR) |
| XmlPath, CdrPath, PdfPath | varchar(300), null | Archivos en el almacenamiento, no en la base de datos |
| SunatCode, SunatMessage | varchar(10), varchar(1000), null | Respuesta de SUNAT |
| SunatObservations | varchar(max), null | JSON |
| SubmissionDate, ResponseDate | datetime2, null | En UTC |
| SubmissionAttempts, NextAttemptAt | int, datetime2 null | Reintentos automáticos (`NextAttemptAt` en UTC; null = no se reintenta solo) |
| Source | tinyint | `Panel` / `Api` |
| ApiKeyId | FK, null | |
| IdempotencyKey | varchar(80), null | Único por empresa: si la API recibe dos veces el mismo pedido, no duplica |
| SalePriceTotal | decimal(18,2) | Valor de venta + impuestos, antes de descontar anticipos (Etapa 8) |
| IsPrepayment | bit | La factura documenta un anticipo recibido |
| PrepaymentsTotal, TaxablePrepayments, ExemptPrepayments, NontaxablePrepayments | decimal(18,2) | Anticipos descontados (con IGV y por afectación) |
| DetractionCode, DetractionPercentage, DetractionAmount, AccountDetraction, DetractionPaymentMethod | char(3), decimal(6,3), decimal(18,2), varchar(30), char(3), null | Operación 1001: catálogos 54 y 59; monto en soles sin decimales |
| PerceptionCode, PerceptionPercentage, PerceptionBase, PerceptionAmount, TotalPerception | char(2), decimal(6,3), decimal(18,2) ×3, null | Operación 2001: régimen 51/52/53, importes en soles |
| WithholdingPercentage, WithholdingBase, WithholdingAmount | decimal(6,3), decimal(18,2) ×2, null | Retención del IGV (3 %) en la moneda de la factura |

**Estados del comprobante**

```
Borrador → Generado → SubmissionPending → Enviado → Aceptado
                                              ├→ AcceptedWithObservations
                                              ├→ Rechazado
                                              └→ SubmissionError (se reintenta)
Aceptado → Anulado (comunicación de baja o resumen aceptado)
```

En el panel se muestran como semáforo: verde (aceptado), ámbar (pendiente / con observaciones), rojo (rechazado).

Desde la Etapa 2 la emisión guarda el comprobante ya firmado directamente en `SubmissionPending` (no pasa por
`Draft` ni `Generated`). `SubmissionError` con `NextAttemptAt` lo reintenta el Worker; sin `NextAttemptAt` espera a
que se corrija algo y se use "Reenviar". Detalle en `docs/EMISION-SUNAT.md`, sección 2.1.

### Integration.DocumentShareLink

Acceso público temporal a la representación impresa de un comprobante aceptado. `CompanyId` mantiene el aislamiento;
`DocumentId` identifica el documento. Nunca se guarda el token recibido por WhatsApp: solo `HashToken`
(SHA-256 hexadecimal, `varchar(64)`, único). `ExpiresAt`, `RevokedAt`, `RevokedBy`, `LastAccessAt` y `Accesses`
permiten vencimiento, revocación y trazabilidad. La pantalla pública solo recibe datos mínimos y el PDF; no XML, CDR,
cliente ni credenciales.

### Billing.DocumentLine
| Campo | Tipo | Nota |
|---|---|---|
| DocumentId | FK | |
| Order | int | |
| ProductId | FK, null | |
| Code, Description, UnitOfMeasure, SunatProductCode | | Copia del producto |
| Quantity | decimal(18,10) | |
| UnitValue | decimal(18,10) | Sin IGV |
| UnitPrice | decimal(18,10) | Con IGV |
| IgvAffectationType | char(2) | |
| IgvPercentage | decimal(5,2) | |
| Discount | decimal(18,2) | |
| SaleValue | decimal(18,2) | Base del ítem |
| Igv, Icbper | decimal(18,2) | |
| Total | decimal(18,2) | |

### Billing.DocumentInstallment
`DocumentId`, `Number`, `Amount`, `DueDate`. Solo cuando la forma de pago es crédito. Las cuotas suman a lo
más el **monto neto pendiente** (total menos detracción y retención).

### Billing.DocumentPrepayment (Etapa 8)
`DocumentId` (borrado en cascada), `CompanyId`, `PrepaymentId` (FK a la factura de anticipo, `Restrict`), `Order`,
`DocumentType`, `SeriesNumber`, `PaymentDate` (date), `Total`, `Taxable`, `Exempt`, `Nontaxable`. Copia de cada anticipo
descontado en una factura; un anticipo se descuenta una sola vez.

### Billing.DespatchAdvice y Billing.DespatchAdviceRelatedDocument (Etapa 8)
- **GuiaRemision:** tipo (`09` remitente o `31` transportista), serie y número, `IssueDate`, `TransferStartDate`,
  motivo (catálogo 20) y `ReasonDescription`, modalidad (catálogo 18), `LM1Vehicle`, `Observations`; partes
  copiadas como texto (destinatario, proveedor, comprador, remitente y quien paga el flete: tipo y número de
  documento y nombre; `FreightPayer`); partida y llegada (dirección, ubigeo y código de establecimiento);
  transportista (RUC, razón social, registro MTC) o vehículo (placa) y conductor (tipo y número de documento,
  nombres, apellidos y licencia); peso bruto y unidad; estado, hash, rutas de XML/CDR/PDF, ticket y respuesta de
  SUNAT, `QrLink`, `IdempotencyKey` y `RowVersion`. Todos los textos en `varchar`/`char`.
- **GuiaRemisionDocumento:** `DespatchAdviceId` (cascada), `CompanyId`, `Order`, `DocumentType` (catálogo 61),
  `Number`, `IssuerRuc`. Hasta 10 documentos relacionados por guía.

### Billing.DailySummary y Billing.DailySummaryLine
- **ResumenDiario:** `CompanyId`, `Identifier` (`RC-AAAAMMDD-n`), `ReferenceDate` (día de las boletas),
  `GenerationDate`, `Ticket`, `Status`, `SunatCode`, `SunatMessage`, `XmlPath`, `CdrPath`, `AttemptQuery`.
- **ResumenDiarioDetalle:** `DailySummaryId`, `DocumentId`, `Condition` (`1` adicionar, `2` modificar, `3` anular).

### Billing.VoidingCommunication y Billing.VoidingCommunicationLine
- **ComunicacionBaja:** igual que el resumen, con identificador `RA-AAAAMMDD-n`.
- **ComunicacionBajaDetalle:** `VoidingCommunicationId`, `DocumentId`, `Reason` (varchar(100)).

### Billing.SunatSubmission (bitácora de intentos)
`CompanyId`, `DocumentId` / `DailySummaryId` / `VoidingCommunicationId` (uno de los tres), `Operation`
(`sendBill`, `sendSummary`, `getStatus`), `Date`, `Successful`, `Code`, `Message`, `DurationMs`.
Sirve para diagnosticar y para explicar al cliente qué pasó.

## 7. Índices principales

- `Document`: único (`CompanyId`, `DocumentType`, `Series`, `Number`); (`CompanyId`, `IssueDate`);
  (`CompanyId`, `Status`); (`Status`, `NextAttemptAt`) para el Worker; único filtrado (`CompanyId`, `IdempotencyKey`).
- `Customer`: (`CompanyId`, `DocumentNumber`). `Product`: (`CompanyId`, `Code`).
- `Company`: único (`AccountId`, `Ruc`). `User`: único (`Email`). `ApiKey`: único (`KeyHash`).
- `RefreshToken`: único (`HashToken`); (`UserId`, `RevokedAt`); (`Session`, `RevokedAt`) para la sesión única.

## 8. Fuera del MVP (no se modela todavía)

Guías de remisión, retenciones y percepciones, detracciones, anticipos, exportación, varios
establecimientos por empresa, webhooks, facturas recurrentes, pagos de la suscripción.
El modelo no los impide: se agregan como tablas o campos nuevos.

## 9. Crear o actualizar la base de datos

```bash
dotnet tool install --global dotnet-ef   # una sola vez, si no lo tienes

# 1. Cadena de conexión local (queda fuera del repo)
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=InvoiceSystemPE;Trusted_Connection=True;TrustServerCertificate=True" --project InvoiceSystemPE.WebAPI

# 2. Crear las tablas (aplica todas las migraciones)
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI

# (database update también carga los datos iniciales con la migración ReferenceData)
```

La migración `ReferenceData` carga los datos iniciales con los scripts de `database/seed`, que solo agregan lo que
falta (ver `database/README.md`).

Comprobación en SQL Server:

```sql
SELECT COUNT(*) FROM sys.tables WHERE name <> '__EFMigrationsHistory';  -- 68
SELECT COUNT(*) FROM [Catalog].[SunatCatalog];       -- 35
SELECT COUNT(*) FROM [Catalog].[SunatCatalogItem];   -- 683
SELECT COUNT(*) FROM [Catalog].[SunatProduct];       -- 52840
SELECT COUNT(*) FROM [Catalog].[Ubigeo];             -- 1893
SELECT COUNT(*) FROM [Catalog].[SunatResponseCode];  -- 2077
```

Cuando cambie el modelo, nueva migración:

```bash
dotnet ef migrations add NombreDelCambio --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI --output-dir DataAccess/EFCore/Migrations
```

La prueba `DataModelTests.The_migrations_are_to_day_with_the_model` falla si se cambia una entidad
y no se crea la migración.

## 10. Catálogos SUNAT en tablas maestras

**Ubigeo**: `Code` char(6) (clave), `Department`, `Province`, `District`.
Los 1 893 distritos del INEI (origen de los datos en la cabecera de `database/seed/03-ubigeo.sql`); se consultan con
`IUbigeoRepository` (en caché).

Decisión del 11 nov 2026: los catálogos no quedan en el código ni en memoria como fuente principal.

| Tabla | Clave | Contenido |
|---|---|---|
| `Catalog` | `smallint` | Número (`"01"`, `"07"`…) y nombre de cada catálogo del Anexo 8 |
| `SunatCatalogItem` | `int` | Código, descripción, `Extras` (JSON con columnas adicionales), `ValidFrom`, `ValidUntil`, `Order`, `Active` |
| `SunatProduct` | `int` | Catálogo 25: código de 8 dígitos (único) y descripción, ~52 800 filas |

- Son tablas **globales** (no llevan `CompanyId`): las comparten todas las empresas.
- **Carga inicial** con la migración `ReferenceData`, que ejecuta los scripts de `database/seed` (decisión 31). Solo agregan lo que falta: no pisan ni borran
  lo que se haya cambiado a mano en las tablas.
- **Lectura:** `ISunatCatalogRepository` (con caché de 30 minutos y `Refresh()`) e `ISunatProductRepository` (consulta
  directa a la tabla). En el código no hay copias de estos datos.
- **Para cambiar un catálogo** basta con modificar la tabla: desactivar un código (`Active = 0`), cambiar
  una descripción, agregar un código o poner una fecha de vigencia.
- Lo que sí queda en código: las **constantes** de los códigos de los que depende la lógica
  (`DocumentType.Invoice = "01"`, `IgvAffectationType.Taxable = "10"`…). El cálculo del IGV necesita
  saber qué significa cada código; eso no se resuelve con una tabla.