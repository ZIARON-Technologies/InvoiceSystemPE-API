namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Constancia de recepción sin divulgar la ruta privada ni afirmar que el pago está aprobado.</summary>
/// <param name="IdPublico">Identificador del voucher.</param>
/// <param name="PendienteRevision">Indica que el documento está pendiente de revisión.</param>
/// <param name="EnviadoEl">Instante UTC de recepción.</param>
/// <param name="Aprobado">Resultado de la revisión, o nulo si está pendiente.</param>
/// <param name="ResueltoEl">Instante UTC de la decisión.</param>
/// <param name="MotivoResolucion">Motivo registrado por el operador.</param>
/// <param name="DestinoId">Destino indicado para la transferencia.</param>
/// <param name="DestinoActivo">Estado actual del destino; un destino inactivo aún puede requerir revisión.</param>
public sealed record VoucherDetalle(Guid IdPublico, bool PendienteRevision, DateTime EnviadoEl, bool? Aprobado, DateTime? ResueltoEl, string MotivoResolucion, Guid? DestinoId = null, bool? DestinoActivo = null);