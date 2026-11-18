namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Por qué se cerró una sesión (token de refresco revocado).
/// </summary>
public enum MotivoRevocacion : byte
{
    /// <summary>
    /// Se cambió por uno nuevo al renovar o al cambiar de empresa. Si vuelve a llegar, se asume robo.
    /// </summary>
    Renovacion = 1,
    /// <summary>
    /// El usuario cerró la sesión.
    /// </summary>
    CierreSesion = 2,
    /// <summary>
    /// El usuario inició sesión en otro navegador o dispositivo (sesión única).
    /// </summary>
    OtraSesion = 3,
    /// <summary>
    /// El usuario cambió su contraseña desde otro navegador.
    /// </summary>
    CambioClave = 4,
    /// <summary>
    /// Se reutilizó un token ya renovado (posible robo): se cerraron todas las sesiones.
    /// </summary>
    Seguridad = 5
}