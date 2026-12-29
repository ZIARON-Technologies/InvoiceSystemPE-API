using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Opciones no sensibles del flujo de correo (sección <c>Correo</c>).</summary>
public sealed class OpcionesCorreo
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Correo";

    /// <summary>Exige confirmar la dirección antes de iniciar sesión.</summary>
    public bool RequiereConfirmacion { get; init; }

    /// <summary>Duración máxima de los enlaces de confirmación y recuperación.</summary>
    public int MinutosVigenciaToken { get; init; } = 60;

    /// <summary>
    /// Minutos para elegir la contraseña nueva desde que se abre el enlace de recuperación o de invitación. Al abrirlo,
    /// el enlace del correo deja de servir: volver a abrirlo exige pedir otro.
    /// </summary>
    public int MinutosFormularioRecuperacion { get; init; } = 15;

    /// <summary>Duración del código corto de recuperación enviado por correo.</summary>
    public int MinutosVigenciaCodigo { get; init; } = 15;

    /// <summary>Intentos que admite un código corto antes de anularse.</summary>
    public int IntentosCodigo { get; init; } = 5;

    /// <summary>
    /// Máximo de correos de enlace o código que una misma cuenta puede pedir por hora (además del límite por IP). Al
    /// pasarlo, la respuesta sigue siendo la misma pero no se envía nada.
    /// </summary>
    public int EnviosPorHora { get; init; } = 5;

    /// <summary>Comprueba que las vigencias y los intentos estén en rangos seguros.</summary>
    public void Validar()
    {
        if (MinutosVigenciaToken is < 5 or > 1440 || MinutosFormularioRecuperacion is < 5 or > 60)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message003);
        }

        if (MinutosVigenciaCodigo is < 5 or > 60 || IntentosCodigo is < 3 or > 10)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message004);
        }

        if (EnviosPorHora is < 2 or > 20)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message005);
        }
    }
}