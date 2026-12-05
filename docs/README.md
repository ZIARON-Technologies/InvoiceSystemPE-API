# Índice de documentación

Este índice separa la documentación de consulta diaria de los antecedentes de implementación. No se eliminan las
fuentes SUNAT ni los contextos por etapa: son evidencia técnica para auditoría, validación y mantenimiento.

## Vigente

| Documento | Uso |
|---|---|
| `PENDIENTES.md` | Única lista de decisiones abiertas, hallazgos y trabajo diferido. |
| `MODELO-DATOS.md` | Modelo actual, migración base y convenciones de persistencia. |
| `MODELO-COMERCIAL.md` | Planes, límites, promociones y decisiones comerciales. |
| `PLAN-SEGURIDAD-COBROS.md` | Checklist funcional de etapa 9 para seguridad, credenciales, suscripciones y pagos; despliegue y pruebas integrales al final. |
| `CATALOGOS-SUNAT.md` | Catálogos y cambios regulatorios vigentes desde 2027. |
| `PLANTILLAS-CORREO.md` | Recursos de correo, marcadores permitidos y seguridad de las plantillas. |
| `GUIA-RAPIDA.md` | Contenido de orientación inicial para una cuenta y empresa nuevas. |
| `SEGURIDAD.md` | Cabeceras, CORS, CSRF, SSRF, límites de tamaño, proxy inverso y llaves de Data Protection. |
| `SOPORTE-RECUPERACION.md` | Procedimiento controlado de recuperación por soporte. |
| `publico/v1/` | Contrato y guía de integración para API keys. |

## Referencia técnica e histórica

- `ETAPA-1-CONTEXTO.md`, `ETAPA-2-CONTEXTO.md`, `ETAPA-3-CONTEXTO.md`, `ETAPA-3-VALIDACION.md`,
  `ETAPA-5-CONTEXTO.md` y `ETAPA-6-CONTEXTO.md` registran alcance, decisiones y pruebas de cada etapa ya cerrada.
- `sunat/` y `sunat/fuentes/` son fuentes normativas y reglas de validación. No se editan ni se eliminan para
  simplificar la navegación.

Los documentos nuevos se agregan solo si son operativos o explican una decisión vigente. Las notas de avance de una
etapa pertenecen a su contexto o a `PENDIENTES.md`; no se crean copias de la misma guía en dos rutas distintas.