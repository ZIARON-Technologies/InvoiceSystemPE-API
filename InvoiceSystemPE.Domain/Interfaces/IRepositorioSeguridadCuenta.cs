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

    /// <summary>Agrega un desafío y elimina los vencidos o usados del mismo usuario.</summary>
    Task AgregarDesafioAsync(DesafioMfa desafio, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Códigos de recuperación MFA aún no usados del usuario.</summary>
    Task<IReadOnlyList<CodigoRecuperacionMfa>> ObtenerCodigosRecuperacionDisponiblesAsync(int usuarioId, CancellationToken cancellationToken = default);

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