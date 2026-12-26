namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Secreto guardado en la base de datos ya cifrado: la clave SOL, el certificado (.pfx en Base64) y su contraseña de
/// cada empresa. Se cifra con ASP.NET Core Data Protection antes de llegar aquí, así que la base nunca tiene el valor
/// legible y, sin las llaves de cifrado (que se guardan fuera de la base), un respaldo robado no sirve.
/// </summary>
public class Secreto : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Nombre único del secreto (el que guarda <see cref="EmpresaCredencial"/>).</summary>
    public string Nombre { get; set; }

    /// <summary>Valor cifrado con Data Protection.</summary>
    public byte[] ValorCifrado { get; set; }
}