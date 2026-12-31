namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos de cuenta y suscripción para la administración de plataforma.</summary>
/// <param name="PublicId">Identificador público de la cuenta.</param>
/// <param name="Name">Nombre de la cuenta.</param>
/// <param name="ContactEmail">Correo de contacto comercial.</param>
/// <param name="Status">Estado comercial calculado al consultar.</param>
/// <param name="PlanCode">Código del plan actual, cuando existe.</param>
/// <param name="PlanName">Nombre del plan actual, cuando existe.</param>
/// <param name="ExpiresAt">Vencimiento UTC de prueba o plan, cuando existe.</param>
/// <param name="PendingVouchers">Cantidad de vouchers pendientes de revisión.</param>
public sealed record PlatformAccountDetail(Guid PublicId, string Name, string ContactEmail, PlatformAccountStatus Status, string PlanCode, string PlanName, DateTime? ExpiresAt, int PendingVouchers);