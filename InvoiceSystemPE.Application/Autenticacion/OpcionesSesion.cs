namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Duración de las sesiones. Se configura en la sección <c>Sesion</c> de appsettings.</summary>
public sealed class OpcionesSesion
{
    /// <summary>Días que dura la sesión sin usarse (cada renovación la extiende).</summary>
    public int DiasRefresco { get; set; } = 7;
}