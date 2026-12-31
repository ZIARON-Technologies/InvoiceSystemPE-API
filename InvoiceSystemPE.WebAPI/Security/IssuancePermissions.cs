using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Security;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Permisos que exige emitir según el documento: facturas y boletas piden <see cref="Permissions.DocumentsIssue"/>;
/// las notas, <see cref="Permissions.NotesIssue"/>; y una nota de crédito que anula la venta completa (motivos 01, 02 y
/// 06), además <see cref="Permissions.DocumentsVoid"/>, porque equivale a anular el comprobante.
/// </summary>
public static class IssuancePermissions
{
    /// <summary>Permisos que debe tener el usuario (todos).</summary>
    /// <param name="data">Datos de la emisión.</param>
    /// <returns>Los permisos requeridos.</returns>
    public static IReadOnlyList<string> Required(IssuanceData data)
    {
        var type = data?.DocumentType?.Trim();
        if (!DocumentType.IsNote(type))
        {
            return [Permissions.DocumentsIssue];
        }

        return type == DocumentType.CreditNote && CreditNoteReason.VoidsFully(data.Note?.ReasonCode?.Trim())
            ? [Permissions.NotesIssue, Permissions.DocumentsVoid]
            : [Permissions.NotesIssue];
    }
}