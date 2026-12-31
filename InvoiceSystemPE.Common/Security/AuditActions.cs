namespace InvoiceSystemPE.Common.Security;

/// <summary>
/// Códigos de acción de la auditoría. Los de seguridad de la cuenta empiezan con <see cref="AccountPrefix"/> y se
/// muestran a su dueño en "Actividad reciente".
/// </summary>
public static class AuditActions
{
    /// <summary>Prefijo de los eventos de seguridad de una cuenta de usuario.</summary>
    public const string AccountPrefix = "account.";

    /// <summary>Inicio de sesión correcto.</summary>
    public const string StartedSession = "account.started-session";

    /// <summary>Inicio de sesión desde un navegador o equipo nuevo.</summary>
    public const string NewTeamSession = "account.new-team-session";

    /// <summary>Contraseña o código incorrecto al iniciar sesión.</summary>
    public const string FailedAttempt = "account.failed-attempt";

    /// <summary>Cuenta bloqueada por intentos fallidos.</summary>
    public const string BlockedAccount = "account.blocked";

    /// <summary>Contraseña cambiada (por el usuario o al recuperarla).</summary>
    public const string CredentialChanged = "account.changed-password";

    /// <summary>Correo confirmado.</summary>
    public const string EmailConfirmed = "account.confirmed-email";

    /// <summary>Verificación en dos pasos activada.</summary>
    public const string ActivatedVerification = "account.activated-verification";

    /// <summary>Verificación en dos pasos desactivada.</summary>
    public const string DeactivatedVerification = "account.deactivated-verification";

    /// <summary>Códigos de recuperación nuevos.</summary>
    public const string NewCodes = "account.new-codes";

    /// <summary>Contraseña confirmada para una acción crítica.</summary>
    public const string Reauthentication = "account.reauthentication";

    /// <summary>Celular verificado.</summary>
    public const string PhoneVerified = "account.verified-phone";

    /// <summary>Acceso restablecido por un administrador o por soporte.</summary>
    public const string ResetAccess = "account.reset-access";

    /// <summary>Un administrador quitó el acceso de un usuario a una empresa.</summary>
    public const string WithdrawnCompanyAccess = "company.withdrawn-access";

    /// <summary>Un administrador restableció el acceso de un usuario (registro del lado de la empresa).</summary>
    public const string ResetCompanyAccess = "company.reset-access";

    /// <summary>Una solicitud autenticada fue rechazada por falta de permiso (HTTP 403).</summary>
    public const string DeniedAccess = "access.denied";

    /// <summary>Un operador de plataforma consultó la auditoría.</summary>
    public const string QueriedAudit = "platform.audit.query";

    /// <summary>Un operador de plataforma consultó los eventos técnicos.</summary>
    public const string QueriedTechnicalEvents = "platform.technical-events.query";

    /// <summary>Un administrador de la empresa consultó la auditoría de su empresa.</summary>
    public const string QueriedCompanyAudit = "security.audit.query";

    /// <summary>Se emitió un comprobante (factura, boleta o nota).</summary>
    public const string IssuedDocument = "document.issued";

    /// <summary>Se solicitó la anulación de un comprobante (comunicación de baja o resumen).</summary>
    public const string RequestedVoidingDocument = "document.requested-voiding";

    /// <summary>Se emitió una guía de remisión.</summary>
    public const string IssuedDespatchAdvice = "despatch-advice.issued";

    /// <summary>Se creó una serie.</summary>
    public const string SeriesCreated = "series.created";

    /// <summary>Se activó o desactivó una serie.</summary>
    public const string SeriesChangedStatus = "series.changed-status";

    /// <summary>Se guardaron las credenciales SUNAT (usuario SOL y certificado) de la empresa.</summary>
    public const string SavedSunatCredentials = "company.sunat-credentials.saved";

    /// <summary>Se registró una empresa.</summary>
    public const string RegisteredCompany = "company.registered";

    /// <summary>Se actualizaron los datos de la empresa.</summary>
    public const string UpdatedCompany = "company.updated";

    /// <summary>Se creó un webhook.</summary>
    public const string CreatedWebhook = "webhook.created";

    /// <summary>Se actualizó un webhook.</summary>
    public const string UpdatedWebhook = "webhook.updated";

    /// <summary>Se regeneró el secreto de un webhook.</summary>
    public const string RegeneratedSecretWebhook = "webhook.regenerated-secret";

    /// <summary>Se eliminó un webhook.</summary>
    public const string DeletedWebhook = "webhook.deleted";

    /// <summary>Llegó una notificación de Izipay firmada (resultado exito si registró el pago, fallido si no coincide o no fue autorizado).</summary>
    public const string NotifiedIzipayPayment = "payment.izipay.notification";

    /// <summary>Se registró un pago verificado con el proveedor (cualquier pasarela); va en la misma operación que el pago.</summary>
    public const string RegisteredVerifiedPayment = "payment.verified";

    /// <summary>Un pago verificado activó un período contratado; va en la misma transacción que el período.</summary>
    public const string AppliedPaidPeriod = "subscription.period.apply";

    /// <summary>El titular envió el voucher de una transferencia; va en la misma transacción que el voucher.</summary>
    public const string RegisteredVoucher = "subscription.voucher.register";

    /// <summary>El titular aceptó las condiciones de un cambio de plan; va en la misma transacción que la aceptación.</summary>
    public const string AcceptedPlanChange = "subscription.change.accept";

    /// <summary>El titular preparó una sesión de pago de Izipay (sin el token).</summary>
    public const string PreparedIzipaySession = "payment.izipay.session";

    /// <summary>Plataforma cerró sin cobro un intento vencido (con su motivo); va en la misma transacción que el cierre.</summary>
    public const string ClosedAttemptWithoutPayment = "platform.payments.attempt.close";

    /// <summary>Se registró un cliente.</summary>
    public const string CreatedCustomer = "customer.created";

    /// <summary>Se modificaron los datos de un cliente.</summary>
    public const string UpdatedCustomer = "customer.updated";

    /// <summary>Se activó o desactivó un cliente.</summary>
    public const string ChangedStatusCustomer = "customer.changed-status";

    /// <summary>Se registró un producto (a mano o al emitir).</summary>
    public const string CreatedProduct = "product.created";

    /// <summary>Se modificó un producto.</summary>
    public const string UpdatedProduct = "product.updated";

    /// <summary>Se activó o desactivó un producto.</summary>
    public const string ChangedStatusProduct = "product.changed-status";

    /// <summary>Se creó un perfil de permisos.</summary>
    public const string CreatedRole = "security.role.created";

    /// <summary>Se modificó un perfil de permisos.</summary>
    public const string UpdatedRole = "security.role.updated";

    /// <summary>Se eliminó un perfil de permisos.</summary>
    public const string DeletedRole = "security.role.deleted";

    /// <summary>Se dio acceso a un usuario a la empresa.</summary>
    public const string AddedUser = "security.user.added";

    /// <summary>Se cambió el perfil o el estado del acceso de un usuario.</summary>
    public const string UpdatedAccessUser = "security.user.updated-access";

    /// <summary>Se reenvió un comprobante a SUNAT.</summary>
    public const string ResentDocument = "document.resent";

    /// <summary>Se envió un comprobante por correo.</summary>
    public const string SentEmailDocument = "document.email-sent";

    /// <summary>Se creó un enlace para compartir un comprobante.</summary>
    public const string CreatedLinkDocument = "document.created-shared-link";

    /// <summary>Se revocó un enlace compartido.</summary>
    public const string RevokedLinkDocument = "document.revoked-link";

    /// <summary>Se descargó el XML, la constancia o el PDF de un comprobante.</summary>
    public const string DownloadedDocument = "document.downloaded";

    /// <summary>Se desactivó la empresa.</summary>
    public const string DeactivatedCompany = "company.deactivate";

    /// <summary>Un usuario se desligó de la empresa.</summary>
    public const string AbandonedCompany = "company.user-left";

    /// <summary>Se cambió o quitó el logo de la empresa.</summary>
    public const string UpdatedLogoCompany = "company.updated-logo";

    /// <summary>Se exportó un reporte (Excel, SIRE o ZIP de documentos).</summary>
    public const string ExportedReport = "report.exported";
}