namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos para crear una entidad financiera de plataforma.</summary>
/// <param name="Codigo">Código estable y único, con letras, números o guiones.</param>
/// <param name="Nombre">Nombre visible de la entidad.</param>
public sealed record SolicitudEntidadFinanciera(string Codigo, string Nombre);

/// <summary>Cambio de nombre y disponibilidad de una entidad financiera.</summary>
/// <param name="Nombre">Nombre visible.</param>
/// <param name="Activa">Indica si admite nuevas revisiones.</param>
public sealed record ActualizacionEntidadFinanciera(string Nombre, bool? Activa);