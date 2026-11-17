# API pública v1

Base: `/api/v1`. Autenticación: cabecera `X-Api-Key`. La key se limita a una empresa y ambiente; jamás se expone
desde JavaScript público. Las operaciones administrativas del panel no forman parte de este contrato.

`POST /api/v1/comprobantes` emite comprobantes; usar `claveIdempotencia` evita duplicados. `GET /api/v1/comprobantes/{idPublico}` consulta comprobantes de la misma empresa.

La colección Postman de esta carpeta no debe contener una key real.
