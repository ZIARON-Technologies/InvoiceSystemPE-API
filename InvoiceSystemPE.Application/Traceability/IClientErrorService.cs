using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Recepción de errores del navegador: valida, depura y encola sin bloquear.</summary>
public interface IClientErrorService
{
    /// <summary>Valida y encola el error.</summary>
    /// <param name="error">Error reportado.</param>
    /// <param name="userPublicId">Usuario del token (no del cuerpo), o null.</param>
    /// <param name="companyPublicId">Empresa activa del token, o null.</param>
    /// <returns>Verdadero si se aceptó; un error de validación si no.</returns>
    ApiResponse<object> Receive(ClientError error, Guid? userPublicId, Guid? companyPublicId);
}