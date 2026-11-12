using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Series;

/// <summary>Datos para crear una serie.</summary>
/// <param name="TipoDocumento">Catálogo 01: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
/// <param name="Codigo">Código de 4 caracteres (F001, B001…).</param>
/// <param name="UltimoNumero">
/// Último número ya usado con esta serie en otro sistema (0 si es nueva). El primer comprobante tomará el siguiente.
/// </param>
public sealed record DatosSerie(string? TipoDocumento, string? Codigo, int? UltimoNumero);

/// <summary>Una serie, como la ve la pantalla.</summary>
/// <param name="TipoDocumento">Código del catálogo 01.</param>
/// <param name="TipoDocumentoNombre">Nombre del tipo ("Factura").</param>
/// <param name="Codigo">Código de la serie.</param>
/// <param name="UltimoNumero">Último número usado.</param>
/// <param name="SiguienteNumero">Número que tomará el próximo comprobante.</param>
/// <param name="Activo">Si se puede usar para emitir.</param>
public sealed record SerieDetalle(string TipoDocumento, string TipoDocumentoNombre, string Codigo, int UltimoNumero, int SiguienteNumero, bool Activo);

/// <summary>Series de numeración de la empresa activa.</summary>
public interface ISeriesService
{
    /// <summary>Todas las series de la empresa, opcionalmente de un solo tipo de documento.</summary>
    Task<IReadOnlyList<SerieDetalle>> ListarAsync(string? tipoDocumento, CancellationToken cancellationToken = default);

    /// <summary>Crea una serie. No puede repetirse el código dentro del mismo tipo de documento.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="datos">Tipo, código y último número usado.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    Task<Resultado<SerieDetalle>> CrearAsync(int empresaId, DatosSerie datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva una serie. Una serie desactivada no se ofrece al emitir, pero sus comprobantes se conservan.
    /// Las series no se borran: su numeración es parte de los registros de SUNAT.
    /// </summary>
    Task<Resultado<SerieDetalle>> CambiarEstadoAsync(string tipoDocumento, string codigo, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class SeriesService(IRepositorioSeries series) : ISeriesService
{
    private const string NoEncontrada = "No encontramos la serie.";

    /// <inheritdoc />
    public async Task<IReadOnlyList<SerieDetalle>> ListarAsync(string? tipoDocumento, CancellationToken cancellationToken = default) =>
        (await series.ListarAsync(Texto.Limpiar(tipoDocumento), cancellationToken)).Select(Mapear).ToList();

    /// <inheritdoc />
    public async Task<Resultado<SerieDetalle>> CrearAsync(int empresaId, DatosSerie datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var errores = new Dictionary<string, string>();

        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        var codigo = string.Empty;
        if (!ReglasSerie.TiposDocumento.ContainsKey(tipo))
        {
            errores["tipoDocumento"] = "Elige el tipo de comprobante.";
        }
        else
        {
            (codigo, var error) = ReglasSerie.ValidarCodigo(tipo, datos.Codigo);
            if (error is not null)
            {
                errores["codigo"] = error;
            }
        }

        var ultimo = datos.UltimoNumero ?? 0;
        if (ultimo is < 0 or >= ReglasSerie.NumeroMaximo)
        {
            errores["ultimoNumero"] = "Escribe un número entre 0 y 99999998 (0 si la serie es nueva).";
        }

        if (errores.Count > 0)
        {
            return Resultado<SerieDetalle>.Invalido(errores);
        }

        if (await series.ObtenerAsync(tipo, codigo, cancellationToken) is not null)
        {
            return Resultado<SerieDetalle>.Conflicto($"Ya tienes la serie {codigo} para {ReglasSerie.TiposDocumento[tipo].ToLowerInvariant()}.");
        }

        var serie = new Serie { EmpresaId = empresaId, TipoDocumento = tipo, Codigo = codigo, UltimoNumero = ultimo };
        series.Agregar(serie);
        await series.GuardarCambiosAsync(cancellationToken);
        return Resultado<SerieDetalle>.Ok(Mapear(serie));
    }

    /// <inheritdoc />
    public async Task<Resultado<SerieDetalle>> CambiarEstadoAsync(string tipoDocumento, string codigo, bool activo, CancellationToken cancellationToken = default)
    {
        var serie = await series.ObtenerAsync(tipoDocumento.Trim(), codigo.Trim().ToUpperInvariant(), cancellationToken);
        if (serie is null)
        {
            return Resultado<SerieDetalle>.NoEncontrado(NoEncontrada);
        }

        serie.Activo = activo;
        await series.GuardarCambiosAsync(cancellationToken);
        return Resultado<SerieDetalle>.Ok(Mapear(serie));
    }

    private static SerieDetalle Mapear(Serie s) => new(
        s.TipoDocumento,
        ReglasSerie.TiposDocumento.GetValueOrDefault(s.TipoDocumento, s.TipoDocumento),
        s.Codigo,
        s.UltimoNumero,
        s.UltimoNumero + 1,
        s.Activo);
}