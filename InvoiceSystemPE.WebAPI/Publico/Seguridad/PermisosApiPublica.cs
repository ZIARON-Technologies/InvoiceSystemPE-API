namespace InvoiceSystemPE.WebAPI.Publico.Seguridad;

/// <summary>Políticas de mínimo privilegio de la API pública.</summary>
public static class PermisosApiPublica
{
    /// <summary>Permite consultar y descargar documentos.</summary>
    public const string Consulta = "api-publica.consulta";

    /// <summary>Permite emitir o enviar documentos.</summary>
    public const string Emision = "api-publica.emision";

    /// <summary>Tipo del permiso asociado a la clave autenticada.</summary>
    public const string Claim = "api-permiso";
}