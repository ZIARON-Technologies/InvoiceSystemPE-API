# Modelo de datos (Etapa 0)

> **Estado: APROBADO (11 nov 2026) e implementado.** Entidades en `Domain/Entities`, configuración de
> EF Core en `Infrastructure/DataAccess/EFCore` y una sola migración `ModeloInicial`. La base
> de datos se crea desde cero con esa migración (**39 tablas** al cierre de la Etapa 8); no existe ninguna base previa.
> Ejecutadas y verificadas en SQL Server local el 11 nov 2026.
> Contexto del producto: `ziaron-foundation/03-products/invoice-system/PLAN-FACTURACION.md` (secciones 4 y 6).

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
    USUARIO ||--o{ TOKEN_REFRESCO : "sesiones abiertas"
    USUARIO ||--o{ CODIGO_RECUPERACION_MFA : "recupera MFA"
    USUARIO ||--o{ DESAFIO_MFA : "valida segundo factor"
    CUENTA ||--o{ PERFIL : define
    PERFIL ||--o{ PERFIL_PERMISO : incluye
    PERFIL ||--o{ EMPRESA_USUARIO : "asignado en"
    EMPRESA ||--o{ EMPRESA_USUARIO : ""
    EMPRESA ||--|| EMPRESA_CREDENCIAL : "nombres de secretos cifrados"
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
| **Plataforma** | Plan, Cuenta, Suscripcion, Usuario, CuentaUsuario, TokenRefresco, Perfil, PerfilPermiso, ApiKey, Auditoria, CodigoRecuperacionMfa, DesafioMfa, CodigoVerificacion | A ZIARON / a la cuenta |
| **Catálogos SUNAT** | Catalogo, CatalogoItem, ProductoSunat, Ubigeo | Globales (sección 10) |
| **Empresa** | Empresa, EmpresaCredencial, EmpresaUsuario, Serie, Cliente, Producto | A cada empresa (RUC emisor) |
| **Emisión** | Comprobante, ComprobanteItem, ComprobanteCuota, ResumenDiario (+Detalle), ComunicacionBaja (+Detalle), EnvioSunat | A cada empresa |

## 2. Decisiones de diseño (aprobadas)

| # | Decisión | Propuesta | Por qué |
|---|---|---|---|
| D1 | Nombres | Entidades en **español** y **sin sufijo** (`Empresa`, `Comprobante`; la base común es `EntidadAuditable`). Tablas en singular, PascalCase y sin prefijos. | Son términos de SUNAT; traducirlos ("Voucher", "Receipt") confunde. El sufijo `Entity` y el prefijo `TB_` son convenciones antiguas que no aportan información. |
| D2 | Claves primarias | **Identity**: `smallint` en configuración (Plan), `int` en maestras (Cuenta, Empresa, Usuario, Serie, Cliente, Producto…) y `bigint` en las de mucho movimiento (Comprobante, ítems, envíos, auditoría). Además, columna **`IdPublico`** (Guid, única) en Cuenta, Usuario, Empresa, Cliente, Producto y Comprobante. | Identity es lo más simple y rápido en SQL Server. La API pública solo muestra `IdPublico`, así nadie deduce cuántos comprobantes hay ni prueba con el ID siguiente. |
| D3 | Notas de crédito y débito | En la **misma tabla** `Comprobante` (tipos 07 y 08), con los campos del documento que modifican. | Tienen la misma estructura (cliente, ítems, totales, envío, CDR). Una sola tabla simplifica listados, reportes y el envío. |
| D4 | Datos del cliente en el comprobante | Se **copian** al comprobante (tipo y número de documento, nombre, dirección) además de guardar `ClienteId`. | El comprobante es un documento legal: no puede cambiar si luego editan al cliente. Lo mismo con los ítems y el producto. |
| D5 | Catálogos SUNAT | **En tablas maestras** globales (`Catalogo`, `CatalogoItem`, `ProductoSunat`), leídas a través de `ICatalogosSunat` e `IProductosSunat`. Ver sección 10. | Si SUNAT agrega o cambia un código, se actualiza la tabla sin modificar ni desplegar el código. |
| D6 | Secretos | `EmpresaCredencial` guarda **solo el nombre de cada secreto**; el certificado, su contraseña y la clave SOL van en la tabla `Secreto` **cifrados con Data Protection** (o en Key Vault con `Secretos:Almacen = KeyVault`). | Regla de seguridad del proyecto. Key Vault cobra por operación; con muchas empresas, la tabla cifrada es más barata y las llaves siguen fuera de la base. |
| D7 | Aislamiento entre empresas | Toda tabla de los grupos Empresa y Emisión lleva `EmpresaId` y un **filtro global** de EF Core. | Un error de programación no puede mostrar datos de otra empresa. |
| D8 | Usuario ↔ cuenta | `CuentaUsuario` indica quién **administra la cuenta** (plan, empresas, API keys). El acceso a cada empresa va aparte en `EmpresaUsuario` con su rol. | Un contador puede ser invitado a empresas de **otras cuentas** sin administrar esas cuentas. |
| D9 | Envío de boletas | El modelo soporta las dos vías: **envío individual** y **resumen diario**. Cuál se usa se decide en la Etapa 2 con la documentación vigente. | Evita rehacer el modelo. |
| D10 | Borrado | **Nunca** se borran comprobantes. Cliente y Producto se desactivan (`Activo = false`). | Obligación de conservar lo emitido. |
| D11 | Tipos de datos | Texto **siempre `varchar`/`char`** (convención `AreUnicode(false)` en `AppDbContext`; nunca `nvarchar`), fechas `datetime2`/`date`, importes `decimal(18,2)`, concurrencia `rowversion`. Nunca `text`, `ntext`, `image`, `datetime`, `smalldatetime` ni `money`. | Pedido del usuario. `text`, `ntext` e `image` están obsoletos en SQL Server; `datetime2` es más preciso que `datetime`; `money` redondea mal en cálculos. |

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
| Codigo | varchar(20), único | `PRUEBA`, `BASICO`, `PRO`, `MULTI` |
| Nombre | varchar(60) | |
| MaxEmpresas, MaxUsuarios, MaxComprobantesMes | int, null = sin límite | Lo que cambia entre planes |
| PermiteApi | bit | |
| Activo | bit | |

Los precios no van aquí todavía (se definen después; el cobro automático es de 2027).

### Cuenta
| Campo | Tipo | Nota |
|---|---|---|
| Nombre | varchar(150) | "Estudio Contable Pérez" |
| CorreoContacto | varchar(254) | |
| Telefono | varchar(20), null | |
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
| Correo | varchar(254), único | Es el inicio de sesión |
| Nombres, ApellidoPaterno, ApellidoMaterno | varchar(80) | Los tres obligatorios. `NombreCompleto` se arma en código (no es columna) |
| PasswordHash | varchar(200) | Hash con sal (nunca la contraseña) |
| CorreoConfirmado | bit | |
| IntentosFallidos, BloqueadoHasta | int, datetime2 null | Protección contra fuerza bruta |
| UltimoAcceso | datetime2, null | |
| Activo | bit | |
| TelefonoVerificado | bit | El celular se verificó con un código: sirve de respaldo del segundo paso. Se pierde al cambiar el celular |
| EnviosCorreo, EnviosCorreoDesde | int, datetime2 null | Límite de correos por cuenta y hora (`Correo:EnviosPorHora`): enlaces y códigos enviados en la ventana actual |
| MfaHabilitado | bit | Verificación en dos pasos (TOTP) activa |
| SecretoTotpProtegido, SecretoTotpPendienteProtegido | varchar(1000), null | Semilla TOTP cifrada con Data Protection (nunca en claro); la pendiente vale hasta `TotpPendienteExpira` |
| TotpPendienteExpira | datetime2, null | Vencimiento del QR aún no confirmado |
| UltimoIntervaloTotpAceptado | bigint, null | Impide reutilizar el mismo código de 30 s |

Al registrarse, cada usuario recibe su propia `Cuenta` (de la que queda como propietario en `CuentaUsuario`).
La contraseña se guarda con el hash de ASP.NET Core Identity (PBKDF2). Tras 5 intentos fallidos seguidos, el
acceso se bloquea 15 minutos (y luego más, de forma progresiva). `CorreoConfirmado` pasa a verdadero con el enlace o
el código de confirmación.

### CuentaUsuario
`CuentaId`, `UsuarioId` (únicos juntos), `EsPropietario` (bit). Quién puede administrar la cuenta.

Modelo base `ModeloInicial`: `Telefono` (varchar(20), null) y `DebeCambiarClave` (bit: entró con una
contraseña temporal que puso un administrador; hasta cambiarla, el token solo sirve para eso).

### Perfil y PerfilPermiso
Perfiles de acceso **de cada cuenta**: definen lo que puede hacer un usuario en una empresa de esa cuenta.

| Campo | Tipo | Nota |
|---|---|---|
| CuentaId | FK | |
| Nombre | varchar(60), único por cuenta | |
| Descripcion | varchar(200), null | |
| EsAdministrador | bit | Tiene todos los permisos (también los futuros); no se edita ni se elimina |
| EsPredefinido | bit | Creado con la cuenta: Administrador, Vendedor, Supervisor, Contador, Solo lectura |

`PerfilPermiso`: `PerfilId` (se borra con el perfil) y `Permiso` (varchar(50), código de
`Common/Seguridad/Permisos.cs`: `clientes.ver`, `comprobantes.emitir`…). Único (`PerfilId`, `Permiso`).
Un perfil con usuarios no se puede eliminar.

### TokenRefresco
Una fila por sesión abierta en un navegador. El token viaja en una cookie HttpOnly; aquí solo queda su hash.

| Campo | Tipo | Nota |
|---|---|---|
| Id | bigint identity | |
| UsuarioId | FK | |
| HashToken | char(64), único | SHA-256 en hexadecimal (nunca el token) |
| Expira | datetime2 | 7 días; cada renovación crea una fila nueva y revoca la anterior |
| RevocadoEl | datetime2, null | Al renovar, cerrar sesión o detectar el reuso de un token ya renovado (se revocan todas) |
| Sesion | uniqueidentifier | Migración `SesionUnica`. Identifica la sesión: se conserva al renovar y al cambiar de empresa. Va en el token de acceso (claim `sid`) |
| MotivoRevocacion | tinyint, null | Migración `SesionUnica`. `MotivoRevocacion`: 1 renovación, 2 cierre de sesión, 3 otra sesión (sesión única), 4 cambio de contraseña, 5 seguridad (reuso de un token renovado) |
| EmpresaId | FK, null | Empresa con la que se trabajaba en la sesión |
| Ip, Navegador | varchar(45), varchar(300), null | Para revisar sesiones abiertas |

### ApiKey
| Campo | Tipo | Nota |
|---|---|---|
| CuentaId | FK | |
| EmpresaId | FK, null | null = sirve para todas las empresas de la cuenta |
| Nombre | varchar(80) | "Sistema de ventas tienda 1" |
| Prefijo | varchar(12) | Parte visible para identificarla (`isk_live_ab12`) |
| HashClave | varchar(100), único | Solo el hash; la clave completa se muestra una única vez |
| Ambiente | tinyint | `Prueba` (sandbox) o `Produccion` |
| Expira, UltimoUso | datetime2, null | |
| Revocada | bit | |

### Auditoria
`CuentaId`, `EmpresaId` (null), `UsuarioId` (null), `ApiKeyId` (null), `Accion`, `Entidad`, `EntidadId`,
`Detalle` (JSON), `Ip`, `Fecha`. Solo se inserta; no se edita ni se borra.

### Seguridad de cuenta: DesafioMfa, CodigoRecuperacionMfa y CodigoVerificacion
- **DesafioMfa:** segundo paso del inicio de sesión. `IdPublico` (lo recibe el navegador), `UsuarioId`, `Expira`
  (`Mfa:MinutosDesafio`), `Intentos` (máximo `Mfa:IntentosDesafio`), `ConsumidoEl` y `CodigoTelefonoEnviado` (ya se
  pidió el código de respaldo al celular: uno por desafío). No da acceso a nada por sí solo; al crear uno nuevo se
  borran los vencidos o usados del usuario.
- **CodigoRecuperacionMfa:** `UsuarioId`, `HashCodigo` (SHA-256 hex del código normalizado, varchar(64) único) y
  `UsadoEl`. Los códigos (10 caracteres, ~50 bits) se muestran una sola vez; regenerarlos reemplaza todos.
- **CodigoVerificacion:** códigos cortos enviados por correo (recuperar la contraseña y confirmar el correo; el del
  celular lo genera y comprueba el proveedor de verificación). `Proposito` (tinyint), `HashCodigo` (PBKDF2, varchar(200): son 6 dígitos y se
  protegen con un hash lento), `CreadoEl`, `Expira` (`Correo:MinutosVigenciaCodigo`), `Intentos` (máximo
  `Correo:IntentosCodigo`) y `ConsumidoEl`. Pedir uno nuevo anula los anteriores. Índice (UsuarioId, Proposito,
  Expira).

## 5. Grupo Empresa

### Empresa
| Campo | Tipo | Nota |
|---|---|---|
| CuentaId | FK | |
| Ruc | char(11) | Único por cuenta |
| RazonSocial | varchar(200) | |
| NombreComercial | varchar(200), null | |
| Direccion, Urbanizacion, Departamento, Provincia, Distrito | varchar(250), varchar(100), varchar(60) | Domicilio fiscal |
| Ubigeo | char(6) | |
| CodigoEstablecimiento | char(4) | `0000` = domicilio fiscal |
| Correo, Telefono, SitioWeb | null | Salen en el PDF |
| LogoRuta | varchar(300), null | Ruta en el almacenamiento |
| Ambiente | tinyint | `Beta` o `Produccion` |
| ModoEnvio | tinyint | `Sunat` u `Ose` |
| FormatoImpresion | tinyint | `A4` o `Ticket80` (predeterminado) |
| ConfiguracionCompleta | bit | Para la configuración guiada |
| CuentaDetracciones | varchar(30), null | Cuenta del Banco de la Nación; se propone en las facturas con detracción (Etapa 8) |
| Activo | bit | |

### EmpresaCredencial (1 a 1 con Empresa)
| Campo | Tipo | Nota |
|---|---|---|
| UsuarioSol | varchar(20), null | Solo el nombre de usuario (no es secreto por sí solo) |
| SecretoClaveSol | varchar(150), null | **Nombre** del secreto (tabla `Secreto`) |
| SecretoCertificado | varchar(150), null | **Nombre** del secreto con el .pfx; su contraseña, el mismo nombre con `-clave` |
| CertificadoVence | datetime2, null | Para la alerta "certificado por vencer" |
| CertificadoTitular | varchar(200), null | |
| OseUrl | varchar(300), null | Si usa OSE |

### Secreto
Valores secretos de las empresas (clave SOL, .pfx en Base64 y su contraseña), **cifrados con Data Protection**; la
base nunca tiene el valor legible y sin las llaves (fuera de la base) un respaldo robado no sirve.

| Campo | Tipo | Nota |
|---|---|---|
| Id | int identity | |
| Nombre | varchar(150), único | El nombre que guarda `EmpresaCredencial` |
| ValorCifrado | varbinary(max) | Cifrado con el propósito `InvoiceSystemPE.Secretos.v1` + el nombre |

### EmpresaUsuario
`EmpresaId`, `UsuarioId` (únicos juntos), `PerfilId` (perfil de la cuenta dueña de la empresa; reemplazó a la
columna `Rol`, que pasó cada rol al perfil del mismo nombre), `Activo`,
`UltimoUso` (datetime2, null): el selector de empresa del panel muestra primero
las usadas más recientemente y al iniciar sesión se entra con la última. `BajaEl` (datetime2, null): **baja
lógica** al quitar el acceso; la fila se conserva (historial y auditoría) pero no aparece en el selector, el panel
ni los reportes. Volver a dar el acceso la reactiva.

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
| Descripcion | varchar(500) | |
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
| MontoEnLetras | varchar(300) | |
| FormaPago | tinyint | `Contado` / `Credito` |
| Observaciones | varchar(500), null | |
| DocumentoModificadoId | FK a Comprobante, null | Solo notas |
| DocModificadoTipo, DocModificadoSerie, DocModificadoNumero | null | Copia, por si el original no está en el sistema |
| MotivoCodigo, MotivoDescripcion | char(2), varchar(250), null | Catálogo 09 (crédito) / 10 (débito) |
| Estado | tinyint | Ver abajo |
| CodigoHash | varchar(100), null | Resumen de la firma (`ds:DigestValue` en Base64; va en el PDF y el QR) |
| RutaXml, RutaCdr, RutaPdf | varchar(300), null | Archivos en el almacenamiento, no en la base de datos |
| SunatCodigo, SunatMensaje | varchar(10), varchar(1000), null | Respuesta de SUNAT |
| SunatObservaciones | varchar(max), null | JSON |
| FechaEnvio, FechaRespuesta | datetime2, null | En UTC |
| IntentosEnvio, ProximoIntento | int, datetime2 null | Reintentos automáticos (`ProximoIntento` en UTC; null = no se reintenta solo) |
| Origen | tinyint | `Panel` / `Api` |
| ApiKeyId | FK, null | |
| ClaveIdempotencia | varchar(80), null | Único por empresa: si la API recibe dos veces el mismo pedido, no duplica |
| TotalPrecioVenta | decimal(18,2) | Valor de venta + impuestos, antes de descontar anticipos (Etapa 8) |
| EsAnticipo | bit | La factura documenta un anticipo recibido |
| TotalAnticipos, AnticiposGravado, AnticiposExonerado, AnticiposInafecto | decimal(18,2) | Anticipos descontados (con IGV y por afectación) |
| DetraccionCodigo, DetraccionPorcentaje, DetraccionMonto, DetraccionCuenta, DetraccionMedioPago | char(3), decimal(6,3), decimal(18,2), varchar(30), char(3), null | Operación 1001: catálogos 54 y 59; monto en soles sin decimales |
| PercepcionCodigo, PercepcionPorcentaje, PercepcionBase, PercepcionMonto, PercepcionTotal | char(2), decimal(6,3), decimal(18,2) ×3, null | Operación 2001: régimen 51/52/53, importes en soles |
| RetencionPorcentaje, RetencionBase, RetencionMonto | decimal(6,3), decimal(18,2) ×2, null | Retención del IGV (3 %) en la moneda de la factura |

**Estados del comprobante**

```
Borrador → Generado → PendienteEnvio → Enviado → Aceptado
                                              ├→ AceptadoConObservaciones
                                              ├→ Rechazado
                                              └→ ErrorEnvio (se reintenta)
Aceptado → Anulado (comunicación de baja o resumen aceptado)
```

En el panel se muestran como semáforo: verde (aceptado), ámbar (pendiente / con observaciones), rojo (rechazado).

Desde la Etapa 2 la emisión guarda el comprobante ya firmado directamente en `PendienteEnvio` (no pasa por
`Borrador` ni `Generado`). `ErrorEnvio` con `ProximoIntento` lo reintenta el Worker; sin `ProximoIntento` espera a
que se corrija algo y se use "Reenviar". Detalle en `docs/EMISION-SUNAT.md`, sección 2.1.

### EnlaceCompartirComprobante

Acceso público temporal a la representación impresa de un comprobante aceptado. `EmpresaId` mantiene el aislamiento;
`ComprobanteId` identifica el documento. Nunca se guarda el token recibido por WhatsApp: solo `HashToken`
(SHA-256 hexadecimal, `varchar(64)`, único). `ExpiraEl`, `RevocadoEl`, `RevocadoPor`, `UltimoAccesoEl` y `Accesos`
permiten vencimiento, revocación y trazabilidad. La pantalla pública solo recibe datos mínimos y el PDF; no XML, CDR,
cliente ni credenciales.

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
`ComprobanteId`, `Numero`, `Monto`, `FechaVencimiento`. Solo cuando la forma de pago es crédito. Las cuotas suman a lo
más el **monto neto pendiente** (total menos detracción y retención).

### ComprobanteAnticipo (Etapa 8)
`ComprobanteId` (borrado en cascada), `EmpresaId`, `AnticipoId` (FK a la factura de anticipo, `Restrict`), `Orden`,
`TipoDocumento`, `SerieNumero`, `FechaPago` (date), `Total`, `Gravado`, `Exonerado`, `Inafecto`. Copia de cada anticipo
descontado en una factura; un anticipo se descuenta una sola vez.

### GuiaRemision y GuiaRemisionDocumento (Etapa 8)
- **GuiaRemision:** tipo (`09` remitente o `31` transportista), serie y número, `FechaEmision`, `FechaInicioTraslado`,
  motivo (catálogo 20) y `DescripcionMotivo`, modalidad (catálogo 18), `VehiculoM1L`, `Observaciones`; partes
  copiadas como texto (destinatario, proveedor, comprador, remitente y quien paga el flete: tipo y número de
  documento y nombre; `PagadorFlete`); partida y llegada (dirección, ubigeo y código de establecimiento);
  transportista (RUC, razón social, registro MTC) o vehículo (placa) y conductor (tipo y número de documento,
  nombres, apellidos y licencia); peso bruto y unidad; estado, hash, rutas de XML/CDR/PDF, ticket y respuesta de
  SUNAT, `EnlaceQr`, `ClaveIdempotencia` y `RowVersion`. Todos los textos en `varchar`/`char`.
- **GuiaRemisionDocumento:** `GuiaRemisionId` (cascada), `EmpresaId`, `Orden`, `TipoDocumento` (catálogo 61),
  `Numero`, `RucEmisor`. Hasta 10 documentos relacionados por guía.

### ResumenDiario y ResumenDiarioDetalle
- **ResumenDiario:** `EmpresaId`, `Identificador` (`RC-AAAAMMDD-n`), `FechaReferencia` (día de las boletas),
  `FechaGeneracion`, `Ticket`, `Estado`, `SunatCodigo`, `SunatMensaje`, `RutaXml`, `RutaCdr`, `IntentosConsulta`.
- **ResumenDiarioDetalle:** `ResumenDiarioId`, `ComprobanteId`, `Condicion` (`1` adicionar, `2` modificar, `3` anular).

### ComunicacionBaja y ComunicacionBajaDetalle
- **ComunicacionBaja:** igual que el resumen, con identificador `RA-AAAAMMDD-n`.
- **ComunicacionBajaDetalle:** `ComunicacionBajaId`, `ComprobanteId`, `Motivo` (varchar(100)).

### EnvioSunat (bitácora de intentos)
`EmpresaId`, `ComprobanteId` / `ResumenDiarioId` / `ComunicacionBajaId` (uno de los tres), `Operacion`
(`sendBill`, `sendSummary`, `getStatus`), `Fecha`, `Exitoso`, `Codigo`, `Mensaje`, `DuracionMs`.
Sirve para diagnosticar y para explicar al cliente qué pasó.

## 7. Índices principales

- `Comprobante`: único (`EmpresaId`, `TipoDocumento`, `Serie`, `Numero`); (`EmpresaId`, `FechaEmision`);
  (`EmpresaId`, `Estado`); (`Estado`, `ProximoIntento`) para el Worker; único filtrado (`EmpresaId`, `ClaveIdempotencia`).
- `Cliente`: (`EmpresaId`, `NumeroDocumento`). `Producto`: (`EmpresaId`, `Codigo`).
- `Empresa`: único (`CuentaId`, `Ruc`). `Usuario`: único (`Correo`). `ApiKey`: único (`HashClave`).
- `TokenRefresco`: único (`HashToken`); (`UsuarioId`, `RevocadoEl`); (`Sesion`, `RevocadoEl`) para la sesión única.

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

# 3. Cargar los catálogos: arrancar la API una vez en Development
dotnet run --project InvoiceSystemPE.WebAPI
```

Al arrancar, la API carga los catálogos en sus tablas si `Database:CargarCatalogosAlIniciar` es `true`
(lo es en Development). En el log debe aparecer: *"Catálogos SUNAT: se agregaron 35 catálogos, 683
códigos y 52840 códigos de producto"*. La segunda vez dirá 0, 0 y 0: solo agrega lo que falta.

Comprobación en SQL Server:

```sql
SELECT COUNT(*) FROM sys.tables WHERE name <> '__EFMigrationsHistory';  -- 28
SELECT COUNT(*) FROM Catalogo;        -- 35
SELECT COUNT(*) FROM CatalogoItem;    -- 683
SELECT COUNT(*) FROM ProductoSunat;   -- 52840
SELECT COUNT(*) FROM Ubigeo;          -- 1893
```

Cuando cambie el modelo, nueva migración:

```bash
dotnet ef migrations add NombreDelCambio --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI --output-dir DataAccess/EFCore/Migrations
```

La prueba `ModeloDatosTests.Las_migraciones_estan_al_dia_con_el_modelo` falla si se cambia una entidad
y no se crea la migración.

## 10. Catálogos SUNAT en tablas maestras

**Ubigeo**: `Codigo` char(6) (clave), `Departamento`, `Provincia`, `Distrito`.
Los 1 893 distritos del INEI (origen en `tools/ubigeo/README.md`); los carga `CatalogosInitializer` junto con
los catálogos y se consultan con `IUbigeos` (en caché).

Decisión del 11 nov 2026: los catálogos no quedan en el código ni en memoria como fuente principal.

| Tabla | Clave | Contenido |
|---|---|---|
| `Catalogo` | `smallint` | Número (`"01"`, `"07"`…) y nombre de cada catálogo del Anexo 8 |
| `CatalogoItem` | `int` | Código, descripción, `Extras` (JSON con columnas adicionales), `VigenteDesde`, `VigenteHasta`, `Orden`, `Activo` |
| `ProductoSunat` | `int` | Catálogo 25: código de 8 dígitos (único) y descripción, ~52 800 filas |

- Son tablas **globales** (no llevan `EmpresaId`): las comparten todas las empresas.
- **Carga inicial** con `CatalogosInitializer`, desde los datos oficiales incluidos en `Common`. Solo
  agrega lo que falta: no pisa ni borra lo que se haya cambiado a mano en las tablas.
- **Lectura:** `ICatalogosSunat` (con caché de 30 minutos y `Refrescar()`) e `IProductosSunat` (consulta
  directa a la tabla). El resto del código nunca lee los datos incluidos en `Common`.
- **Para cambiar un catálogo** basta con modificar la tabla: desactivar un código (`Activo = 0`), cambiar
  una descripción, agregar un código o poner una fecha de vigencia.
- Lo que sí queda en código: las **constantes** de los códigos de los que depende la lógica
  (`TipoDocumento.Factura = "01"`, `TipoAfectacionIgv.Gravado = "10"`…). El cálculo del IGV necesita
  saber qué significa cada código; eso no se resuelve con una tabla.