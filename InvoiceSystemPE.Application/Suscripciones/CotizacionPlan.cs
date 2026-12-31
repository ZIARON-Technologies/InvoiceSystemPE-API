using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Vista informativa del precio vigente; no crea una orden ni garantiza el precio futuro.</summary>
/// <param name="CodigoPlan">Código del plan seleccionado.</param>
/// <param name="NombrePlan">Nombre del plan seleccionado.</param>
/// <param name="Ciclo">Ciclo seleccionado.</param>
/// <param name="ImporteReferencial">Precio vigente del catálogo en soles.</param>
/// <param name="ConsultadoEl">Instante UTC en que se consultó el catálogo.</param>
/// <param name="EsReferencial">Indica que aún no existe orden ni pago.</param>
public sealed record CotizacionPlan(string CodigoPlan, string NombrePlan, CicloFacturacion Ciclo, decimal ImporteReferencial, DateTime ConsultadoEl, bool EsReferencial);