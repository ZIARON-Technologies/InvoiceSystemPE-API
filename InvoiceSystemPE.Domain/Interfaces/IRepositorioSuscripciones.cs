using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Estado comercial de cuentas y consumos para aplicar límites sin duplicar consultas.
/// </summary>
public interface IRepositorioSuscripciones
{
    /// <summary>Comprueba si el crédito propio o heredado de un período tiene una devolución registrada.</summary>
    Task<bool> CreditoObservadoAsync(int cuentaId, long periodoId, CancellationToken cancellationToken = default);

    /// <summary>Planes activos para compararlos en la pantalla comercial.</summary>
    Task<IReadOnlyList<Plan>> ListarPlanesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Suscripcion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="desdeUtc">Valor de entrada 'desdeUtc'.</param>
    /// <param name="hastaUtc">Fin exclusivo del período de consumo en UTC.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, DateTime hastaUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si una persona ya consume el cupo de usuarios de la cuenta por administrarla o por tener acceso vigente
    /// a cualquiera de sus empresas.
    /// </summary>
    /// <param name="cuentaId">Cuenta dueña de las empresas.</param>
    /// <param name="usuarioId">Persona a consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si la persona ya está incluida en el cupo.</returns>
    Task<bool> UsuarioUsaCupoAsync(int cuentaId, int usuarioId, CancellationToken cancellationToken = default);
}