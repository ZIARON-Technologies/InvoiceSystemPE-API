namespace InvoiceSystemPE.Application.Companies;

/// <summary>Logo de la empresa en Base64, para subirlo o mostrarlo.</summary>
/// <param name="Base64Content">Imagen PNG o JPG en Base64; vacío o <c>null</c> al consultar si no tiene.</param>
public sealed record CompanyLogo(string Base64Content)
{
    /// <summary>Tipo de la imagen ("image/png" o "image/jpeg"), para mostrarla.</summary>
    public string ContentType { get; init; }
}