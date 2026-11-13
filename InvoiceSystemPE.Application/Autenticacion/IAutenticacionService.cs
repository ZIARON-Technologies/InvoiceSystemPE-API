using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Registro, inicio y cierre de sesión, renovación y cambio de empresa.</summary>
public interface IAutenticacionService
{
    /// <summary>Crea el usuario con su propia cuenta y abre la sesión.</summary>
    Task<ResultadoAutenticacion<Sesion>> RegistrarAsync(SolicitudRegistro solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    Task<ResultadoAutenticacion<Sesion>> IniciarSesionAsync(SolicitudInicioSesion solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Cambia el token de refresco por uno nuevo y un token de acceso nuevo (rotación).</summary>
    Task<ResultadoAutenticacion<Sesion>> RenovarAsync(string? tokenRefresco, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>Revoca la sesión de este navegador. No falla si el token no existe.</summary>
    Task CerrarSesionAsync(string? tokenRefresco, CancellationToken cancellationToken = default);

    /// <summary>Pasa la sesión a otra empresa del usuario (nuevo token de acceso y de refresco).</summary>
    Task<ResultadoAutenticacion<Sesion>> CambiarEmpresaAsync(string? tokenRefresco, Guid empresaIdPublico, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario ("Elige tu empresa"), las usadas más recientemente primero, de a <paramref name="top"/>
    /// por página (<paramref name="pagina"/> empieza en 1).
    /// </summary>
    Task<PaginaEmpresas> BuscarEmpresasAsync(Guid usuarioIdPublico, string? texto, int top, int pagina = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Solicitud para recuperar la contraseña. Pendiente: el envío del correo con el enlace (necesita el
    /// servicio de correo). Nunca revela si el correo tiene cuenta.
    /// </summary>
    Task SolicitarRecuperacionAsync(string? correo, CancellationToken cancellationToken = default);
}