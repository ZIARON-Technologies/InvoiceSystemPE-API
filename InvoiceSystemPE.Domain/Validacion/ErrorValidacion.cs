namespace InvoiceSystemPE.Domain.Validacion;

/// <summary>Agrega un error de validación con su código trazable opcional.</summary>
/// <param name="campo">Campo afectado.</param>
/// <param name="mensaje">Mensaje de validación.</param>
/// <param name="messageCode">Código del mensaje.</param>
internal delegate void ValidationErrorHandler(string campo, string mensaje, string messageCode = null);
/// <summary>
/// Un problema encontrado al validar un comprobante antes de enviarlo.
/// </summary>
/// <param name="Campo">Dato observado, en notación de la API: "cliente.numeroDocumento", "items[2].cantidad"…</param>
/// <param name="Mensaje">Explicación para el usuario, en español.</param>
/// <param name="MessageCode">Código estable del mensaje cuando se conoce.</param>
public sealed record ErrorValidacion(string Campo, string Mensaje, string MessageCode = null);

/// <summary>
/// Límites que dependen de la norma vigente y pueden cambiar; no van fijos en la lógica.
/// </summary>
/// <param name="MontoBoletaRequiereCliente">
/// Importe a partir del cual la boleta debe identificar al cliente con documento y nombre
/// (Reglamento de Comprobantes de Pago). Monto por confirmar: duda B2 de <c>docs/PENDIENTES.md</c>.
/// </param>
/// <param name="TasasIgvPermitidas">Tasas del IGV que acepta SUNAT (ERR-3291), en porcentaje.</param>
public sealed record ReglasValidacion(decimal MontoBoletaRequiereCliente = 700m, IReadOnlyList<decimal> TasasIgvPermitidas = null)
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public IReadOnlyList<decimal> TasasIgv { get; } = TasasIgvPermitidas ?? [18m, 10.5m];
}