namespace InvoiceSystemPE.WebAPI.Public.Security;

/// <summary>Políticas de mínimo privilegio de la API pública.</summary>
public static class PublicApiPermissions
{
    /// <summary>Permite consultar y descargar documentos.</summary>
    public const string Query = "public-api.query";

    /// <summary>Permite emitir o enviar documentos.</summary>
    public const string Issuance = "public-api.issuance";

    /// <summary>Tipo del permiso asociado a la clave autenticada.</summary>
    public const string Claim = "api-permission";
}