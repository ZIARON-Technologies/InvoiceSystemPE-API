using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de los datos de protección de la cuenta: desafíos MFA, códigos de recuperación MFA y códigos de
/// verificación. Los cambios se confirman con <see cref="IRepositorioUsuarios.GuardarCambiosAsync"/> (mismo contexto).
/// </summary>
public interface IRepositorioSeguridadCuenta
{
    /// <summary>Desafío MFA por su identificador público, con su usuario.</summary>
    Task<DesafioMfa> ObtenerDesafioAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Consume una vez un desafío vigente antes de abrir sesión.</summary>
    Task<bool> ConsumirDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default);

    /// <summary>Cuenta atómicamente un intento fallido y cierra el desafío al alcanzar el límite.</summary>
    Task<bool> RegistrarFalloDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default);

    /// <summary>Agrega un desafío y elimina los vencidos o usados del mismo usuario.</summary>
    Task AgregarDesafioAsync(DesafioMfa desafio, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Invalida los desafíos MFA pendientes de un usuario.</summary>
    Task InvalidarDesafiosAsync(int usuarioId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Códigos de recuperación MFA aún no usados del usuario.</summary>
    Task<IReadOnlyList<CodigoRecuperacionMfa>> ObtenerCodigosRecuperacionDisponiblesAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Consume de forma atómica un código de recuperación que todavía no se usó.</summary>
    Task<bool> ConsumirCodigoRecuperacionAsync(int usuarioId, string hash, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Consume juntos un desafío y un código de recuperación; ninguno se consume si el otro no está disponible.</summary>
    Task<bool> ConsumirCodigoYDesafioAsync(DesafioMfa desafio, string hash, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza todos los códigos de recuperación del usuario por los hashes indicados.</summary>
    Task ReemplazarCodigosRecuperacionAsync(int usuarioId, IEnumerable<string> hashes, CancellationToken cancellationToken = default);

    /// <summary>Elimina los códigos de recuperación del usuario (al desactivar MFA).</summary>
    Task EliminarCodigosRecuperacionAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>El código de verificación más reciente que sigue vigente para ese propósito, o nulo.</summary>
    Task<CodigoVerificacion> ObtenerCodigoVigenteAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Marca como consumidos los códigos vigentes del usuario para ese propósito.</summary>
    Task InvalidarCodigosAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Agrega un código de verificación.</summary>
    void AgregarCodigo(CodigoVerificacion codigo);
}