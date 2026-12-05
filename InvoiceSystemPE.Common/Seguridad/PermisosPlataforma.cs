namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>Capacidades operativas del personal de plataforma, independientes de los permisos por empresa.</summary>
public static class PermisosPlataforma
{
    /// <summary>Consultar pagos y comprobantes de transferencia para revisión.</summary>
    public const string PagosConsultar = "plataforma.pagos.consultar";

    /// <summary>Decidir sobre transferencias y registrar la resolución.</summary>
    public const string PagosResolver = "plataforma.pagos.resolver";

    /// <summary>Administrar entidades financieras de la plataforma.</summary>
    public const string PagosConfigurar = "plataforma.pagos.configurar";

    /// <summary>Asignar y revocar capacidades operativas de plataforma.</summary>
    public const string PermisosAdministrar = "plataforma.permisos.administrar";

    /// <summary>Consultar la auditoría y los eventos técnicos de toda la plataforma (la consulta queda auditada).</summary>
    public const string AuditoriaConsultar = "plataforma.auditoria.consultar";
}