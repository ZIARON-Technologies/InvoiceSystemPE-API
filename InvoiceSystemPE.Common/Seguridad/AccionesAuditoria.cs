namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>
/// Códigos de acción de la auditoría. Los de seguridad de la cuenta empiezan con <see cref="PrefijoCuenta"/> y se
/// muestran a su dueño en "Actividad reciente".
/// </summary>
public static class AccionesAuditoria
{
    /// <summary>Prefijo de los eventos de seguridad de una cuenta de usuario.</summary>
    public const string PrefijoCuenta = "cuenta.";

    /// <summary>Inicio de sesión correcto.</summary>
    public const string SesionIniciada = "cuenta.sesion-iniciada";

    /// <summary>Inicio de sesión desde un navegador o equipo nuevo.</summary>
    public const string SesionNuevoEquipo = "cuenta.sesion-nuevo-equipo";

    /// <summary>Contraseña o código incorrecto al iniciar sesión.</summary>
    public const string IntentoFallido = "cuenta.intento-fallido";

    /// <summary>Cuenta bloqueada por intentos fallidos.</summary>
    public const string CuentaBloqueada = "cuenta.bloqueada";

    /// <summary>Contraseña cambiada (por el usuario o al recuperarla).</summary>
    public const string ClaveCambiada = "cuenta.clave-cambiada";

    /// <summary>Correo confirmado.</summary>
    public const string CorreoConfirmado = "cuenta.correo-confirmado";

    /// <summary>Verificación en dos pasos activada.</summary>
    public const string VerificacionActivada = "cuenta.verificacion-activada";

    /// <summary>Verificación en dos pasos desactivada.</summary>
    public const string VerificacionDesactivada = "cuenta.verificacion-desactivada";

    /// <summary>Códigos de recuperación nuevos.</summary>
    public const string CodigosNuevos = "cuenta.codigos-nuevos";

    /// <summary>Contraseña confirmada para una acción crítica.</summary>
    public const string Reautenticacion = "cuenta.reautenticacion";

    /// <summary>Celular verificado.</summary>
    public const string TelefonoVerificado = "cuenta.telefono-verificado";

    /// <summary>Acceso restablecido por un administrador o por soporte.</summary>
    public const string AccesoRestablecido = "cuenta.acceso-restablecido";

    /// <summary>Un administrador quitó el acceso de un usuario a una empresa.</summary>
    public const string AccesoEmpresaRetirado = "empresa.acceso-retirado";

    /// <summary>Un administrador restableció el acceso de un usuario (registro del lado de la empresa).</summary>
    public const string AccesoEmpresaRestablecido = "empresa.acceso-restablecido";

    /// <summary>Una solicitud autenticada fue rechazada por falta de permiso (HTTP 403).</summary>
    public const string AccesoDenegado = "acceso.denegado";

    /// <summary>Un operador de plataforma consultó la auditoría.</summary>
    public const string AuditoriaConsultada = "plataforma.auditoria.consultar";

    /// <summary>Un operador de plataforma consultó los eventos técnicos.</summary>
    public const string EventosTecnicosConsultados = "plataforma.eventos-tecnicos.consultar";

    /// <summary>Un administrador de la empresa consultó la auditoría de su empresa.</summary>
    public const string AuditoriaEmpresaConsultada = "seguridad.auditoria.consultar";

    /// <summary>Se emitió un comprobante (factura, boleta o nota).</summary>
    public const string ComprobanteEmitido = "comprobante.emitido";

    /// <summary>Se solicitó la anulación de un comprobante (comunicación de baja o resumen).</summary>
    public const string ComprobanteAnulacionSolicitada = "comprobante.anulacion-solicitada";

    /// <summary>Se emitió una guía de remisión.</summary>
    public const string GuiaRemisionEmitida = "guia-remision.emitida";

    /// <summary>Se creó una serie.</summary>
    public const string SerieCreada = "serie.creada";

    /// <summary>Se activó o desactivó una serie.</summary>
    public const string SerieEstadoCambiado = "serie.estado-cambiado";

    /// <summary>Se guardaron las credenciales SUNAT (usuario SOL y certificado) de la empresa.</summary>
    public const string CredencialesSunatGuardadas = "empresa.credenciales-sunat.guardadas";

    /// <summary>Se registró una empresa.</summary>
    public const string EmpresaRegistrada = "empresa.registrada";

    /// <summary>Se actualizaron los datos de la empresa.</summary>
    public const string EmpresaActualizada = "empresa.actualizada";

    /// <summary>Se creó un webhook.</summary>
    public const string WebhookCreado = "webhook.creado";

    /// <summary>Se actualizó un webhook.</summary>
    public const string WebhookActualizado = "webhook.actualizado";

    /// <summary>Se regeneró el secreto de un webhook.</summary>
    public const string WebhookSecretoRegenerado = "webhook.secreto-regenerado";

    /// <summary>Se eliminó un webhook.</summary>
    public const string WebhookEliminado = "webhook.eliminado";

    /// <summary>Llegó una notificación de Izipay firmada (resultado exito si registró el pago, fallido si no coincide o no fue autorizado).</summary>
    public const string PagoIzipayNotificado = "pago.izipay.notificacion";

    /// <summary>Se registró un pago verificado con el proveedor (cualquier pasarela); va en la misma operación que el pago.</summary>
    public const string PagoVerificadoRegistrado = "pago.verificado";

    /// <summary>Un pago verificado activó un período contratado; va en la misma transacción que el período.</summary>
    public const string PeriodoPagadoAplicado = "suscripcion.periodo.aplicar";

    /// <summary>El titular envió el voucher de una transferencia; va en la misma transacción que el voucher.</summary>
    public const string VoucherRegistrado = "suscripcion.voucher.registrar";

    /// <summary>El titular aceptó las condiciones de un cambio de plan; va en la misma transacción que la aceptación.</summary>
    public const string CambioPlanAceptado = "suscripcion.cambio.aceptar";

    /// <summary>El titular preparó una sesión de pago de Izipay (sin el token).</summary>
    public const string SesionIzipayPreparada = "pago.izipay.sesion";

    /// <summary>Plataforma cerró sin cobro un intento vencido (con su motivo); va en la misma transacción que el cierre.</summary>
    public const string IntentoCerradoSinPago = "plataforma.pagos.intento.cerrar";

    /// <summary>Se registró un cliente.</summary>
    public const string ClienteCreado = "cliente.creado";

    /// <summary>Se modificaron los datos de un cliente.</summary>
    public const string ClienteActualizado = "cliente.actualizado";

    /// <summary>Se activó o desactivó un cliente.</summary>
    public const string ClienteEstadoCambiado = "cliente.estado-cambiado";

    /// <summary>Se registró un producto (a mano o al emitir).</summary>
    public const string ProductoCreado = "producto.creado";

    /// <summary>Se modificó un producto.</summary>
    public const string ProductoActualizado = "producto.actualizado";

    /// <summary>Se activó o desactivó un producto.</summary>
    public const string ProductoEstadoCambiado = "producto.estado-cambiado";

    /// <summary>Se creó un perfil de permisos.</summary>
    public const string PerfilCreado = "seguridad.perfil.creado";

    /// <summary>Se modificó un perfil de permisos.</summary>
    public const string PerfilActualizado = "seguridad.perfil.actualizado";

    /// <summary>Se eliminó un perfil de permisos.</summary>
    public const string PerfilEliminado = "seguridad.perfil.eliminado";

    /// <summary>Se dio acceso a un usuario a la empresa.</summary>
    public const string UsuarioAgregado = "seguridad.usuario.agregado";

    /// <summary>Se cambió el perfil o el estado del acceso de un usuario.</summary>
    public const string UsuarioAccesoActualizado = "seguridad.usuario.acceso-actualizado";

    /// <summary>Se reenvió un comprobante a SUNAT.</summary>
    public const string ComprobanteReenviado = "comprobante.reenviado";

    /// <summary>Se envió un comprobante por correo.</summary>
    public const string ComprobanteCorreoEnviado = "comprobante.enviado-correo";

    /// <summary>Se creó un enlace para compartir un comprobante.</summary>
    public const string ComprobanteEnlaceCreado = "comprobante.enlace-compartido-creado";

    /// <summary>Se revocó un enlace compartido.</summary>
    public const string ComprobanteEnlaceRevocado = "comprobante.enlace-revocado";

    /// <summary>Se descargó el XML, la constancia o el PDF de un comprobante.</summary>
    public const string ComprobanteDescargado = "comprobante.descargado";

    /// <summary>Se desactivó la empresa.</summary>
    public const string EmpresaDesactivada = "empresa.desactivar";

    /// <summary>Un usuario se desligó de la empresa.</summary>
    public const string EmpresaAbandonada = "empresa.usuario-salio";

    /// <summary>Se cambió o quitó el logo de la empresa.</summary>
    public const string EmpresaLogoActualizado = "empresa.logo-actualizado";

    /// <summary>Se exportó un reporte (Excel, SIRE o ZIP de documentos).</summary>
    public const string ReporteExportado = "reporte.exportado";
}