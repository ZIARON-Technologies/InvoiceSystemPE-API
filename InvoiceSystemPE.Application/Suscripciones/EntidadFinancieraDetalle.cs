namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Entidad financiera disponible para la revisión de transferencias.</summary>
/// <param name="IdPublico">Identificador público.</param>
/// <param name="Codigo">Código estable.</param>
/// <param name="Nombre">Nombre visible.</param>
/// <param name="Activa">Indica si se puede usar para nuevas revisiones.</param>
public sealed record EntidadFinancieraDetalle(Guid IdPublico, string Codigo, string Nombre, bool Activa);