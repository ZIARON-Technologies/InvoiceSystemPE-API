# Recuperación de acceso por soporte

Procedimiento para cuando una persona **no puede entrar por sí misma**: perdió su contraseña y ya no tiene acceso a su
correo, o perdió su teléfono con la aplicación de autenticación y también sus códigos de recuperación. Última
actualización: 19 nov 2026.

## Antes de llegar a soporte

Primero se agotan los caminos de autoservicio, en este orden:

1. **Recuperar la contraseña** con el enlace o el código de 6 dígitos que llega al correo (`/auth/recovery`).
2. **Segundo paso sin el teléfono:** un código de recuperación o, si verificó su celular y hay proveedor, un código
   por mensaje de texto o llamada.
3. **Un administrador de la empresa** puede usar "Restablecer acceso" en Seguridad → Usuarios para las personas cuya
   cuenta administra (nunca la suya). Da una contraseña temporal nueva, desactiva la verificación en dos pasos de esa
   persona y cierra sus sesiones.

Soporte interviene solo si nada de lo anterior es posible, por ejemplo cuando quien perdió el acceso es el **dueño**
de la cuenta.

## Verificar la identidad (obligatorio)

Restablecer un acceso equivocado entrega una empresa entera a otra persona. Nunca se restablece solo porque alguien
lo pida por chat o por teléfono. Se exige **todo** lo siguiente y se deja constancia en el ticket:

1. La solicitud llega desde un medio registrado de la empresa: el correo de la empresa en su ficha, o el teléfono de
   la empresa (se devuelve la llamada al número registrado, no al que llamó).
2. Documento de identidad de la persona (foto del DNI o carné de extranjería) que coincide con los nombres de la cuenta.
3. Prueba de vínculo con la empresa: ficha RUC donde aparece como representante legal, o carta firmada por el
   representante legal que autoriza a esa persona.
4. Un dato que solo conoce el cliente: el RUC y la razón social de las empresas registradas, el plan contratado o el
   número aproximado de comprobantes del último mes.

Si algo no coincide, no se restablece y se informa al correo registrado de la cuenta que hubo un intento.

## Restablecer

Lo ejecuta solo el equipo de operaciones, en el servidor de la API (necesita su configuración y la cadena de
conexión; no hay un endpoint público para esto):

```powershell
dotnet run --project InvoiceSystemPE.WebAPI -- soporte restablecer-acceso --correo persona@empresa.pe --ticket T-123
```

- Genera una **contraseña temporal** que se muestra una sola vez en la consola; al entrar, la persona debe crear una
  propia.
- **Desactiva** la verificación en dos pasos y borra sus códigos de recuperación.
- **Cierra** todas sus sesiones.
- **Avisa** por correo a la persona (si hay proveedor) y queda en la auditoría con la acción
  `cuenta.acceso-restablecido`, el origen `soporte` y la referencia del ticket (máximo 40 caracteres, sin datos
  personales).

## Entregar la contraseña temporal

- Por un canal distinto al de la solicitud cuando sea posible (por ejemplo, llamada al teléfono registrado de la
  empresa). Nunca por el mismo chat donde se pidió ni en el ticket.
- Recomendarle que, al entrar, active otra vez la verificación en dos pasos y guarde sus códigos de recuperación.

## Después

- Cerrar el ticket con: quién pidió, qué se verificó (sin copiar el documento de identidad), hora del restablecimiento
  y quién lo ejecutó.
- Si hubo sospecha de suplantación, revisar la "Actividad reciente" de la cuenta y la auditoría de la empresa.