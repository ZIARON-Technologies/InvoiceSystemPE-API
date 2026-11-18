# Etapa 5 — Panel completo

Última actualización: 18 nov 2026.

## Objetivo

Cerrar las capacidades de operación diaria del panel para una empresa y para un estudio contable que administra varias: indicadores reales, alertas, configuración guiada y reportes/exportación. La fuente de datos es la API; la UI no usa cifras ficticias.

## Alcance activo

1. Panel de empresa: ventas del día/mes, comprobantes emitidos, pendientes, rechazados, últimos documentos y ventas de los últimos siete días.
2. Vista multiempresa: solo empresas con acceso activo del usuario autenticado, sin aceptar un identificador de cuenta o empresa desde el cliente.
3. Alertas: rechazados, pendientes de SUNAT y certificado próximo a vencer.
4. Reporte de ventas por período (hasta doce meses) y descarga CSV UTF-8 compatible con Excel.
5. Configuración guiada reutilizando datos de empresa, certificado, usuario SOL y series ya existentes. **Hecha**:
   una cuenta sin empresas se bloquea en el wizard de primera empresa, fuera del panel; tras registrarla muestra
   el estado real de esos requisitos y permite omitir los opcionales.
6. Consulta Basic de Decolecta para RUC/DNI: confirmada para el alta de empresa. El endpoint Full se reserva para una futura ficha tributaria avanzada porque no aporta datos necesarios a la emisión actual.
7. Administración de catálogos y refresco de caché, con autorización explícita de plataforma.

## Seguridad aplicada al bloque

- El panel de empresa requiere empresa activa y permiso `comprobantes.ver`.
- Los reportes requieren `reportes.ver`.
- La vista multiempresa deriva las empresas desde `EmpresaUsuario` del token autenticado; no recibe IDs manipulables del navegador.
- Los totales consideran solo comprobantes aceptados o aceptados con observaciones; los pendientes y rechazados se muestran separados y nunca se suman como venta.
- El CSV escapa cada campo y se entrega como descarga; no se escribe en disco del servidor.
- La gestión de API keys solo aparece y se puede abrir si el plan de la empresa permite API pública; la API vuelve a comprobarlo al listar, crear y consumir una clave.
- El certificado configurado informa si está vigente, próximo a vencer (60 días) o vencido, sin exponer su contenido ni secretos.

## Diferido de forma explícita

- Confirmación de correo, recuperación de contraseña y proveedor real de correo (pendientes E1-E3).
- Pruebas automatizadas, visuales, SQL Server, SUNAT beta, Key Vault y flujos completos: se ejecutarán juntas al cierre de todas las etapas, según decisión de Wilmer.
- El reporte se descarga inicialmente como CSV compatible con Excel. Un `.xlsx` nativo solo se añadirá tras elegir una librería y documentar su licencia.
- La administración de catálogos, planes, cotizaciones, cupones y descuentos no se expone a los administradores
  de una empresa cliente. Requiere una identidad interna de plataforma, roles separados, MFA y auditoría. El
  diseño comercial está en `docs/MODELO-COMERCIAL.md`; su implementación corresponde a la etapa de pagos/CRM.

## Criterio de cierre de código

- API y UI compilan sin advertencias.
- Las rutas de panel y reportes consumen datos reales sin romper el aislamiento multiempresa.
- No se agregan secretos, URL de proveedor ni valores de entorno al código fuente.
- La configuración guiada no simula datos ni crea configuración por defecto: informa el estado real y solo exige
  registrar una empresa; series y certificado quedan claramente señalados como requisitos para emitir.
