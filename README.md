# InvoiceSystemPE-API

Backend del sistema de **facturación electrónica SUNAT (Perú)**: emisión de facturas, boletas, notas de crédito y débito, resumen diario y comunicación de baja, con **panel web multiempresa** (repo `InvoiceSystemPE-UI`) y **API pública** para integradores.

> Plan del producto, glosario y cronograma: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`.

## Requisitos

- .NET SDK 10 (ver `global.json`)
- SQL Server local o Azure SQL (a partir de la Etapa 1)

## Ejecutar

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project InvoiceSystemPE.WebAPI     # API → /swagger (solo en Development), /api/health
dotnet run --project InvoiceSystemPE.Worker     # Procesos en segundo plano
```

## Arquitectura (Clean Architecture)

| Carpeta de solución | Proyecto | Responsabilidad |
|---|---|---|
| 1. Domain Layer | `InvoiceSystemPE.Domain` | Entidades, interfaces y reglas de negocio (cálculo de totales e IGV) |
| | `InvoiceSystemPE.Common` | Enums, constantes y catálogos SUNAT |
| 2. Infrastructure Layer | `InvoiceSystemPE.Infrastructure` | EF Core + SQL, repositorios, almacenamiento (Blob), secretos (Key Vault), correo |
| | `InvoiceSystemPE.Sunat` | XML UBL 2.1, firma digital, ZIP, cliente SOAP SUNAT/OSE, lectura del CDR |
| | `InvoiceSystemPE.Documents` | Representación impresa: PDF A4, ticket 80 mm, QR |
| 3. Application Layer | `InvoiceSystemPE.Application` | Casos de uso, DTOs, validaciones, mapeos |
| 4. Presentation Layer | `InvoiceSystemPE.WebAPI` | Endpoints REST, middleware, autenticación (JWT y API keys), Swagger |
| | `InvoiceSystemPE.Worker` | Segundo plano: envíos a SUNAT, reintentos, tickets, resumen diario |
| 5. Tests | `InvoiceSystemPE.UnitTests` | Pruebas unitarias y de arquitectura |
| | `InvoiceSystemPE.IntegrationTests` | Pruebas de la API en memoria y contra el ambiente beta de SUNAT |

## Flujo de ramas (Git Flow simplificado)

```
feature/*  ──PR──▶  develop  ──PR──▶  main
                     (staging)         (producción)
hotfix/*   sale de main ──PR──▶ main y develop
```

- `main` y `develop` están protegidas: todo cambio entra por **pull request**.
- Cada PR ejecuta el pipeline de CI (`.github/workflows/ci.yml`): compilación + pruebas.

---

Desarrollado por ZIARON Technologies.
