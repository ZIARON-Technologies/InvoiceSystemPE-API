namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consultas y registro de los avisos de renovación de suscripciones pagadas.</summary>
public interface IRepositorioAvisosRenovacion
{
    /// <summary>
    /// Suscripciones activas y pagadas de cuentas activas cuyo período termina en el rango indicado, sin un período
    /// siguiente ya contratado ni bloqueo por pago.
    /// </summary>
    /// <param name="desde">Inicio UTC del rango (inclusive).</param>
    /// <param name="hasta">Fin UTC del rango (exclusivo).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Suscripciones por vencer con los propietarios a quienes avisar.</returns>
    Task<IReadOnlyList<SuscripcionPorVencer>> PorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);

    /// <summary>Indica si el aviso ya se registró para la cuenta desde la fecha indicada.</summary>
    /// <param name="cuentaId">Cuenta avisada.</param>
    /// <param name="accion">Acción de auditoría del aviso.</param>
    /// <param name="desde">Inicio UTC del día del aviso.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si el aviso ya salió.</returns>
    Task<bool> AvisoRegistradoAsync(int cuentaId, string accion, DateTime desde, CancellationToken cancellationToken = default);

    /// <summary>Deja constancia del aviso en la auditoría de la cuenta.</summary>
    /// <param name="cuentaId">Cuenta avisada.</param>
    /// <param name="accion">Acción de auditoría del aviso.</param>
    /// <param name="fechaUtc">Fecha UTC del registro.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Tarea de la operación.</returns>
    Task RegistrarAvisoAsync(int cuentaId, string accion, DateTime fechaUtc, CancellationToken cancellationToken = default);
}

/// <summary>Suscripción pagada cuyo período termina pronto.</summary>
/// <param name="CuentaId">Cuenta dueña de la suscripción.</param>
/// <param name="NombrePlan">Nombre visible del plan contratado.</param>
/// <param name="Vence">Fin UTC del período vigente.</param>
/// <param name="Propietarios">Correo y nombre de los propietarios activos de la cuenta.</param>
public sealed record SuscripcionPorVencer(int CuentaId, string NombrePlan, DateTime Vence, IReadOnlyList<(string Correo, string Nombre)> Propietarios);