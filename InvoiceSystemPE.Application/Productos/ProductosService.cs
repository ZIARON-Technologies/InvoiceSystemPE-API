using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Productos;

/// <summary>Datos editables de un producto o servicio de la empresa.</summary>
public sealed record DatosProducto(string Codigo, string Descripcion, string UnidadMedida, decimal PrecioUnitario,
    string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat);

/// <summary>Producto listo para mostrar o elegir al emitir.</summary>
public sealed record ProductoDetalle(Guid IdPublico, string Codigo, string Descripcion, string UnidadMedida,
    decimal PrecioUnitario, string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat, bool Activo);

public interface IProductosService
{
    Task<Pagina<ProductoDetalle>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);
    Task<Resultado<ProductoDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ProductoDetalle>> CrearAsync(int empresaId, DatosProducto datos, CancellationToken cancellationToken = default);
    Task<Resultado<ProductoDetalle>> ActualizarAsync(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken = default);
    Task<Resultado<ProductoDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ProductosService(IRepositorioProductos productos, ICatalogosSunat catalogos) : IProductosService
{
    private const int TamanoMaximo = 100;

    public async Task<Pagina<ProductoDetalle>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await productos.BuscarAsync(Texto.Limpiar(texto), incluirInactivos, pagina, tamano, cancellationToken);
        return new Pagina<ProductoDetalle>(items.Select(Mapear).ToList(), total, pagina, tamano);
    }

    public async Task<Resultado<ProductoDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);
        return producto is null ? Resultado<ProductoDetalle>.NoEncontrado("No encontramos el producto.") : Resultado<ProductoDetalle>.Ok(Mapear(producto));
    }

    public async Task<Resultado<ProductoDetalle>> CrearAsync(int empresaId, DatosProducto datos, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarAsync(datos, cancellationToken);
        if (!validacion.EsValido)
        {
            return Resultado<ProductoDetalle>.Invalido(validacion.Errores);
        }

        if (await productos.ExisteCodigoAsync(validacion.Codigo, null, cancellationToken))
        {
            return Resultado<ProductoDetalle>.Conflicto("Ya tienes un producto con ese código.");
        }

        var producto = new Producto { EmpresaId = empresaId };
        Aplicar(producto, validacion);
        productos.Agregar(producto);
        await productos.GuardarCambiosAsync(cancellationToken);
        return Resultado<ProductoDetalle>.Ok(Mapear(producto));
    }

    public async Task<Resultado<ProductoDetalle>> ActualizarAsync(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarAsync(datos, cancellationToken);
        if (!validacion.EsValido)
        {
            return Resultado<ProductoDetalle>.Invalido(validacion.Errores);
        }

        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);
        if (producto is null)
        {
            return Resultado<ProductoDetalle>.NoEncontrado("No encontramos el producto.");
        }

        if (await productos.ExisteCodigoAsync(validacion.Codigo, producto.Id, cancellationToken))
        {
            return Resultado<ProductoDetalle>.Conflicto("Ya tienes otro producto con ese código.");
        }

        Aplicar(producto, validacion);
        await productos.GuardarCambiosAsync(cancellationToken);
        return Resultado<ProductoDetalle>.Ok(Mapear(producto));
    }

    public async Task<Resultado<ProductoDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);
        if (producto is null)
        {
            return Resultado<ProductoDetalle>.NoEncontrado("No encontramos el producto.");
        }

        producto.Activo = activo;
        await productos.GuardarCambiosAsync(cancellationToken);
        return Resultado<ProductoDetalle>.Ok(Mapear(producto));
    }

    private async Task<ProductoValidado> ValidarAsync(DatosProducto datos, CancellationToken cancellationToken)
    {
        var errores = new Dictionary<string, string>();
        var codigo = Texto.Limpiar(datos.Codigo)?.ToUpperInvariant();
        var descripcion = Texto.Limpiar(datos.Descripcion);
        var unidad = Texto.Limpiar(datos.UnidadMedida)?.ToUpperInvariant();
        var moneda = Texto.Limpiar(datos.Moneda)?.ToUpperInvariant();
        var afectacion = Texto.Limpiar(datos.TipoAfectacionIgv);
        var codigoSunat = Texto.Limpiar(datos.CodigoProductoSunat);

        if (codigo is null || codigo.Length > 30 || !codigo.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.'))
            errores["codigo"] = "Escribe un código de hasta 30 caracteres (letras, números, guion, guion bajo o punto).";
        if (descripcion is null || descripcion.Length > 500)
            errores["descripcion"] = "Escribe una descripción de hasta 500 caracteres.";
        if (datos.PrecioUnitario < 0 || datos.PrecioUnitario > 9999999999.999999m)
            errores["precioUnitario"] = "El precio debe estar entre 0 y 9 999 999 999.999999.";
        if (unidad is null || !await catalogos.EsValidoAsync("03", unidad, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
            errores["unidadMedida"] = "Elige una unidad de medida válida de SUNAT.";
        if (moneda is null || !await catalogos.EsValidoAsync("02", moneda, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
            errores["moneda"] = "Elige una moneda válida de SUNAT.";
        if (afectacion is null || !await catalogos.EsValidoAsync("07", afectacion, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
            errores["tipoAfectacionIgv"] = "Elige una afectación de IGV válida de SUNAT.";
        if (codigoSunat is not null && (codigoSunat.Length != 8 || !codigoSunat.All(char.IsDigit)))
            errores["codigoProductoSunat"] = "El código de producto SUNAT debe tener 8 dígitos.";

        return new ProductoValidado(codigo, descripcion, unidad, datos.PrecioUnitario, moneda, afectacion, datos.AfectoIcbper, codigoSunat, errores);
    }

    private sealed record ProductoValidado(string Codigo, string Descripcion, string UnidadMedida, decimal PrecioUnitario,
        string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat,
        IReadOnlyDictionary<string, string> Errores)
    {
        public bool EsValido => Errores.Count == 0;
    }

    private static void Aplicar(Producto producto, ProductoValidado datos)
    {
        producto.Codigo = datos.Codigo;
        producto.Descripcion = datos.Descripcion;
        producto.UnidadMedida = datos.UnidadMedida;
        producto.PrecioUnitario = datos.PrecioUnitario;
        producto.Moneda = datos.Moneda;
        producto.TipoAfectacionIgv = datos.TipoAfectacionIgv;
        producto.AfectoIcbper = datos.AfectoIcbper;
        producto.CodigoProductoSunat = datos.CodigoProductoSunat;
    }

    private static ProductoDetalle Mapear(Producto producto) => new(producto.IdPublico, producto.Codigo,
        producto.Descripcion, producto.UnidadMedida, producto.PrecioUnitario, producto.Moneda,
        producto.TipoAfectacionIgv, producto.AfectoIcbper, producto.CodigoProductoSunat, producto.Activo);
}