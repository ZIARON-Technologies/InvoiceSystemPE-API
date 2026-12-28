using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Seguridad;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>
/// Permisos que exige emitir según el documento: facturas y boletas piden <see cref="Permisos.ComprobantesEmitir"/>;
/// las notas, <see cref="Permisos.NotasEmitir"/>; y una nota de crédito que anula la venta completa (motivos 01, 02 y
/// 06), además <see cref="Permisos.ComprobantesAnular"/>, porque equivale a anular el comprobante.
/// </summary>
public static class PermisosEmision
{
    /// <summary>Permisos que debe tener el usuario (todos).</summary>
    /// <param name="datos">Datos de la emisión.</param>
    /// <returns>Los permisos requeridos.</returns>
    public static IReadOnlyList<string> Requeridos(DatosEmision datos)
    {
        var tipo = datos?.TipoDocumento?.Trim();
        if (!TipoDocumento.EsNota(tipo))
        {
            return [Permisos.ComprobantesEmitir];
        }

        return tipo == TipoDocumento.NotaCredito && MotivoNotaCredito.AnulaTotalmente(datos.Nota?.MotivoCodigo?.Trim())
            ? [Permisos.NotasEmitir, Permisos.ComprobantesAnular]
            : [Permisos.NotasEmitir];
    }
}