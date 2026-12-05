namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Solicitud de asignación o revocación de un permiso global.</summary>
/// <param name="Codigo">Capacidad de plataforma que se administra.</param>
/// <param name="Activo">Indica si se concede o revoca.</param>
/// <param name="ExpiraEl">Vencimiento UTC opcional para una concesión.</param>
/// <param name="Motivo">Motivo operativo de la modificación.</param>
public sealed record SolicitudPermisoPlataforma(string Codigo, bool? Activo, DateTime? ExpiraEl, string Motivo);