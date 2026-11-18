using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Registro, inicio y cierre de sesión, renovación y cambio de empresa.
/// </summary>
public interface IAutenticacionService
{
    /// <summary>
    /// Crea el usuario con su propia cuenta, sin abrir una sesión.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ResultadoAutenticacion<bool>> RegistrarAsync(SolicitudRegistro solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida las credenciales y abre una sesión con la empresa activa que corresponda.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ResultadoAutenticacion<Sesion>> IniciarSesionAsync(SolicitudInicioSesion solicitud, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia el token de refresco por uno nuevo y un token de acceso nuevo (rotación).
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ResultadoAutenticacion<Sesion>> RenovarAsync(string tokenRefresco, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revoca la sesión de este navegador. No falla si el token no existe.
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task CerrarSesionAsync(string tokenRefresco, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pasa la sesión a otra empresa del usuario (nuevo token de acceso y de refresco).
    /// </summary>
    /// <param name="tokenRefresco">Valor de entrada 'tokenRefresco'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ResultadoAutenticacion<Sesion>> CambiarEmpresaAsync(string tokenRefresco, Guid empresaIdPublico, ClienteSesion cliente, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario ("Elige tu empresa"), las usadas más recientemente primero, de a <paramref name="top"/>
    /// por página (<paramref name="pagina"/> empieza en 1).
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<PaginaEmpresas> BuscarEmpresasAsync(Guid usuarioIdPublico, string texto, int top, int pagina = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Solicitud para recuperar la contraseña. Pendiente: el envío del correo con el enlace (necesita el
    /// servicio de correo). Nunca revela si el correo tiene cuenta.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SolicitarRecuperacionAsync(string correo, CancellationToken cancellationToken = default);
}