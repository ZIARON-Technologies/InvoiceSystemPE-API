namespace InvoiceSystemPE.Domain.Traceability;

/// <summary>Registro de auditoría para la consulta administrativa.</summary>
/// <param name="Date">Fecha y hora UTC.</param>
/// <param name="Action">Código de la acción.</param>
/// <param name="Result">Resultado.</param>
/// <param name="Entity">Tipo de lo afectado.</param>
/// <param name="EntityId">Identificador de lo afectado.</param>
/// <param name="Detail">Detalle (JSON) sin secretos.</param>
/// <param name="Ip">IP del cliente.</param>
/// <param name="Correlation">Identificador de seguimiento.</param>
/// <param name="UserPublicId">Usuario que actuó.</param>
/// <param name="UserEmail">Correo del usuario que actuó.</param>
/// <param name="CompanyPublicId">Empresa afectada.</param>
/// <param name="RucCompany">RUC de la empresa afectada.</param>
/// <param name="PublicIdAccount">Cuenta afectada.</param>
public sealed record AuditLogEntry(DateTime Date, string Action, string Result, string Entity, string EntityId, string Detail, string Ip, string Correlation,
    Guid? UserPublicId, string UserEmail, Guid? CompanyPublicId, string RucCompany, Guid? PublicIdAccount);