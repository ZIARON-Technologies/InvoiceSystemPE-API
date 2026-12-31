namespace InvoiceSystemPE.Domain.Models;

/// <summary>Suscripción pagada cuyo período termina pronto.</summary>
/// <param name="AccountId">Cuenta dueña de la suscripción.</param>
/// <param name="PlanName">Nombre visible del plan contratado.</param>
/// <param name="Expires">Fin UTC del período vigente.</param>
/// <param name="Owners">Correo y nombre de los propietarios activos de la cuenta.</param>
public sealed record ExpiringSubscription(int AccountId, string PlanName, DateTime Expires, IReadOnlyList<(string Email, string Name)> Owners);