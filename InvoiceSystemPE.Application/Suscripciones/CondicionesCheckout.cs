using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones de la orden que el propietario confirma antes de preparar el pago.</summary>
/// <param name="CodigoPlan">Código del plan.</param>
/// <param name="Ciclo">Ciclo contratado.</param>
/// <param name="Importe">Importe en soles.</param>
/// <param name="MaxEmpresas">Límite de empresas, o nulo si no tiene límite.</param>
/// <param name="MaxUsuarios">Límite de usuarios, o nulo si no tiene límite.</param>
/// <param name="MaxComprobantesMes">Límite mensual de comprobantes, o nulo si no tiene límite.</param>
/// <param name="PermiteApi">Indica si se incluye la API pública.</param>
/// <param name="Cupon">Desglose promocional cuando la orden utiliza un cupón.</param>
public sealed record CondicionesCheckout(string CodigoPlan, CicloFacturacion Ciclo, decimal Importe, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, CondicionesCupon Cupon = null);