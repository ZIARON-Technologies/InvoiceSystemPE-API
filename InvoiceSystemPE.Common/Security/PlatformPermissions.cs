namespace InvoiceSystemPE.Common.Security;

/// <summary>Capacidades operativas del personal de plataforma, independientes de los permisos por empresa.</summary>
public static class PlatformPermissions
{
    /// <summary>Consultar pagos y comprobantes de transferencia para revisión.</summary>
    public const string PaymentsQuery = "platform.payments.query";

    /// <summary>Decidir sobre transferencias y registrar la resolución.</summary>
    public const string PaymentsResolve = "platform.payments.resolve";

    /// <summary>Administrar entidades financieras de la plataforma.</summary>
    public const string PaymentsConfigure = "platform.payments.configure";

    /// <summary>Asignar y revocar capacidades operativas de plataforma.</summary>
    public const string PermissionsManage = "platform.permissions.manage";

    /// <summary>Consultar la auditoría y los eventos técnicos de toda la plataforma (la consulta queda auditada).</summary>
    public const string AuditQuery = "platform.audit.query";
}