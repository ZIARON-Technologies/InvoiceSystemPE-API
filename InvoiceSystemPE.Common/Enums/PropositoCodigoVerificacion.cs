namespace InvoiceSystemPE.Common.Enums;

/// <summary>Para qué se emitió un código de verificación de un solo uso.</summary>
public enum PropositoCodigoVerificacion
{
    /// <summary>Restablecer la contraseña con un código enviado por correo (alternativa al enlace).</summary>
    RecuperacionClave = 1,

    /// <summary>Confirmar el correo con un código (reservado; hoy se confirma por enlace).</summary>
    ConfirmacionCorreo = 2,

    /// <summary>Verificar un teléfono para usarlo como respaldo por SMS (reservado hasta tener proveedor).</summary>
    VerificacionTelefono = 3
}