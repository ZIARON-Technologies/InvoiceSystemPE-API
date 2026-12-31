namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos de cuenta y suscripción para la administración de plataforma.</summary>
/// <param name="IdPublico">Identificador público de la cuenta.</param>
/// <param name="Nombre">Nombre de la cuenta.</param>
/// <param name="CorreoContacto">Correo de contacto comercial.</param>
/// <param name="Estado">Estado comercial calculado al consultar.</param>
/// <param name="CodigoPlan">Código del plan actual, cuando existe.</param>
/// <param name="NombrePlan">Nombre del plan actual, cuando existe.</param>
/// <param name="VenceEl">Vencimiento UTC de prueba o plan, cuando existe.</param>
/// <param name="VouchersPendientes">Cantidad de vouchers pendientes de revisión.</param>
public sealed record CuentaPlataformaDetalle(Guid IdPublico, string Nombre, string CorreoContacto, EstadoCuentaPlataforma Estado, string CodigoPlan, string NombrePlan, DateTime? VenceEl, int VouchersPendientes);