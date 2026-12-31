namespace InvoiceSystemPE.Common.Security;

/// <summary>
/// Códigos de los permisos de empresa que exige la autorización de la API. El catálogo (grupos, orden, perfiles
/// predefinidos) está en las tablas <c>Security.PermissionGroup</c>, <c>Security.Permission</c> y
/// <c>Security.RoleTemplate</c>, y sus nombres en los textos traducidos. El perfil de administrador los tiene todos.
/// Para agregar uno: constante aquí y su fila (con sus textos es-PE y en-US) en los scripts de semilla.
/// </summary>
public static class Permissions
{
    /// <summary>
    /// Define el valor constante ViewDocuments.
    /// </summary>
    public const string ViewDocuments = "documents.view";

    /// <summary>
    /// Define el valor constante DocumentsIssue.
    /// </summary>
    public const string DocumentsIssue = "documents.issue";

    /// <summary>
    /// Define el valor constante DocumentsVoid.
    /// </summary>
    public const string DocumentsVoid = "documents.void";

    /// <summary>Emitir notas de crédito y débito.</summary>
    public const string NotesIssue = "notes.issue";

    /// <summary>Consultar guías de remisión.</summary>
    public const string ViewDespatchAdvices = "despatchAdvices.view";

    /// <summary>Emitir guías de remisión.</summary>
    public const string DespatchAdvicesIssue = "despatchAdvices.issue";

    /// <summary>
    /// Define el valor constante ViewCustomers.
    /// </summary>
    public const string ViewCustomers = "customers.view";

    /// <summary>
    /// Define el valor constante CustomersEdit.
    /// </summary>
    public const string CustomersEdit = "customers.edit";

    /// <summary>
    /// Define el valor constante ViewProducts.
    /// </summary>
    public const string ViewProducts = "products.view";

    /// <summary>
    /// Define el valor constante ProductsEdit.
    /// </summary>
    public const string ProductsEdit = "products.edit";

    /// <summary>
    /// Define el valor constante ViewReports.
    /// </summary>
    public const string ViewReports = "reports.view";

    /// <summary>
    /// Define el valor constante CompanyEdit.
    /// </summary>
    public const string CompanyEdit = "company.edit";

    /// <summary>Certificado digital y usuario SOL de la empresa.</summary>
    public const string CredentialCompany = "company.credentials";

    /// <summary>API keys y webhooks.</summary>
    public const string IntegrationsManage = "integrations.manage";

    /// <summary>
    /// Define el valor constante SecurityManage.
    /// </summary>
    public const string SecurityManage = "security.manage";

    /// <summary>Consultar la actividad (auditoría) de la empresa.</summary>
    public const string ViewAudit = "audit.view";
}