namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Duración de las sesiones. Se configura en la sección <c>Sesion</c> de appsettings.</summary>
public sealed class UserSessionOptions
{
    /// <summary>
    /// Días que dura la sesión sin usarse (cada renovación la extiende).
    /// </summary>
    public int RefreshDays { get; set; }

    /// <summary>
    /// Una sola sesión por usuario: al iniciar sesión en otro navegador o dispositivo, se cierran las demás (quien
    /// estaba dentro ve el aviso en su siguiente acción). Evita que una cuenta se comparta entre varias personas;
    /// para eso, cada una debe tener su propio usuario.
    /// </summary>
    public bool UniqueSession { get; set; }
}