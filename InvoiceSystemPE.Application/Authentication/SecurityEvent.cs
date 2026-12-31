namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Evento de seguridad de la cuenta, para "Actividad reciente".</summary>
/// <param name="Action">Código de la acción.</param>
/// <param name="Description">Qué pasó, en lenguaje claro.</param>
/// <param name="Date">Cuándo (UTC).</param>
/// <param name="Ip">Desde qué IP, si se conoce.</param>
/// <param name="Alert">Merece atención (intentos fallidos, bloqueo, equipo nuevo, desactivaciones).</param>
public sealed record SecurityEvent(string Action, string Description, DateTime Date, string Ip, bool Alert);