# Guía rápida para empezar a facturar

Esta es la base de contenido que el panel mostrará a una cuenta nueva. La guía no sustituye la validación ante SUNAT;
cada empresa debe confirmar sus propios datos, certificado y credenciales antes de emitir en producción.

1. **Crea o elige una empresa.** Registra el RUC y verifica la razón social, domicilio fiscal y contacto. Una cuenta
   nueva no puede emitir hasta que tenga una empresa seleccionada.
2. **Configura las series.** Crea las series que usarás para factura electrónica, boleta electrónica y, cuando aplique,
   notas. La numeración la asigna InvoiceSystemPE y no debe modificarse manualmente.
3. **Registra las credenciales SUNAT y el certificado.** Empieza en beta para validar el flujo. El certificado y la
   clave SOL nunca se muestran ni se guardan como texto en la base de datos.
4. **Registra productos y clientes.** Puedes consultar RUC o DNI; revisa los datos antes de guardarlos. La emisión
   conserva una copia legal de los datos aunque luego edites el cliente o producto.
5. **Emite y revisa el estado.** Un comprobante solo queda listo para entregar cuando SUNAT lo acepta, con o sin
   observaciones. Si hay un error temporal, el Worker lo reintenta según la configuración.
6. **Entrega el comprobante.** Descarga PDF/XML, comparte un enlace temporal por WhatsApp o envíalo por correo cuando
   exista un proveedor configurado. Un enlace compartido puede vencer o revocarse desde el panel.

## Seguridad recomendada

- Confirma el correo cuando el envío real esté configurado.
- Activa la verificación en dos pasos desde Mi perfil y guarda los códigos de recuperación en un lugar seguro.
- No compartas API keys, contraseña SOL, certificados ni códigos de verificación.
- Revoca cualquier API key o enlace compartido que ya no necesites.

## Integradores

Si usas un POS o sistema propio, crea una API key desde la empresa y sigue
`docs/publico/v1/API-PUBLICA-V1.md`. Usa una empresa de pruebas y una key de ambiente `test` antes de pasar a
producción.
