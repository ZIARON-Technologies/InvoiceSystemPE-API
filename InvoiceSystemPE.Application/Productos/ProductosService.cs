using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Productos;

/// <summary>
/// Datos editables de un producto o servicio de la empresa.
/// </summary>
public sealed record DatosProducto(string Codigo, string Descripcion, string UnidadMedida, decimal PrecioUnitario,
    string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat);

/// <summary>
/// Producto listo para mostrar o elegir al emitir.
/// </summary>
public sealed record ProductoDetalle(Guid IdPublico, string Codigo, string Descripcion, string UnidadMedida,
    decimal PrecioUnitario, string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat, bool Activo)
{
    /// <summary>En cuántos comprobantes vigentes se vendió.</summary>
    public int Ventas { get; init; }

    /// <summary>Fecha de la última venta (hora de Perú).</summary>
    public DateTime? UltimaVenta { get; init; }
}

public interface IProductosService
{

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="tipoAfectacionIgv">Familia de afectación del IGV (10, 20 o 30); vacío: todas.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Pagina<ProductoDetalle>>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default, string tipoAfectacionIgv = null);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ProductoDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ProductoDetalle>> CrearAsync(int empresaId, DatosProducto datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ProductoDetalle>> ActualizarAsync(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ProductoDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ProductosService(IRepositorioProductos productos, ICatalogosSunat catalogos, IRegistroAuditoria auditoria) : IProductosService
{

    /// <summary>
    /// Define el valor constante TamanoMaximo.
    /// </summary>
    private const int TamanoMaximo = 100;

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="tipoAfectacionIgv">Familia de afectación del IGV (10, 20 o 30); vacío: todas.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Pagina<ProductoDetalle>>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default, string tipoAfectacionIgv = null)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await productos.BuscarAsync(TextHelper.Clean(texto), incluirInactivos, pagina, tamano, cancellationToken, TextHelper.Clean(tipoAfectacionIgv));
        var ventas = await productos.VentasAsync(items.Select(p => p.Id).ToList(), cancellationToken);
        var detalles = items.Select(p =>
        {
            var (cantidad, ultima) = ventas.GetValueOrDefault(p.Id);
            return Mapear(p) with { Ventas = cantidad, UltimaVenta = ultima };
        }).ToList();

        return ApiResponse<Pagina<ProductoDetalle>>.Ok(new Pagina<ProductoDetalle>(detalles, total, pagina, tamano), AppResponseMessages.Operations.ProductsListed, AppResponseCodes.Messages.Operations.ProductsListed);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductoDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);

        return producto is null ? ApiResponse<ProductoDetalle>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound) : ApiResponse<ProductoDetalle>.Ok(Mapear(producto), AppResponseMessages.Operations.ProductRetrieved, AppResponseCodes.Messages.Operations.ProductRetrieved);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductoDetalle>> CrearAsync(int empresaId, DatosProducto datos, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarAsync(datos, cancellationToken);
        if (!validacion.EsValido)
        {
            return ApiResponse<ProductoDetalle>.Invalid(validacion.Errores);
        }

        if (await productos.ExisteCodigoAsync(validacion.Codigo, null, cancellationToken))
        {
            return ApiResponse<ProductoDetalle>.Conflict(AppResponseMessages.Product.CodeExists, AppResponseCodes.Messages.Product.CodeExists);
        }

        var producto = new Producto { EmpresaId = empresaId };
        Aplicar(producto, validacion);
        productos.Agregar(producto);
        await productos.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ProductoCreado, empresaId, nameof(Producto), producto.IdPublico.ToString(), new { producto.Codigo, producto.Descripcion }, cancellationToken);

        return ApiResponse<ProductoDetalle>.Ok(Mapear(producto), AppResponseMessages.Operations.ProductCreated, AppResponseCodes.Messages.Operations.ProductCreated);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductoDetalle>> ActualizarAsync(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarAsync(datos, cancellationToken);
        if (!validacion.EsValido)
        {
            return ApiResponse<ProductoDetalle>.Invalid(validacion.Errores);
        }

        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);
        if (producto is null)
        {
            return ApiResponse<ProductoDetalle>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound);
        }

        if (await productos.ExisteCodigoAsync(validacion.Codigo, producto.Id, cancellationToken))
        {
            return ApiResponse<ProductoDetalle>.Conflict(AppResponseMessages.Product.OtherCodeExists, AppResponseCodes.Messages.Product.OtherCodeExists);
        }

        Aplicar(producto, validacion);
        await productos.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ProductoActualizado, producto.EmpresaId, nameof(Producto), producto.IdPublico.ToString(), new { producto.Codigo, producto.Descripcion }, cancellationToken);

        return ApiResponse<ProductoDetalle>.Ok(Mapear(producto), AppResponseMessages.Operations.ProductUpdated, AppResponseCodes.Messages.Operations.ProductUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ProductoDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default)
    {
        var producto = await productos.ObtenerAsync(idPublico, cancellationToken);
        if (producto is null)
        {
            return ApiResponse<ProductoDetalle>.NotFound(AppResponseMessages.Product.NotFound, AppResponseCodes.Messages.Product.NotFound);
        }

        producto.Activo = activo;
        await productos.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ProductoEstadoCambiado, producto.EmpresaId, nameof(Producto), producto.IdPublico.ToString(), new { producto.Codigo, producto.Descripcion, Activo = activo }, cancellationToken);

        return ApiResponse<ProductoDetalle>.Ok(Mapear(producto), AppResponseMessages.Operations.ProductStatusUpdated, AppResponseCodes.Messages.Operations.ProductStatusUpdated);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    private async Task<ProductoValidado> ValidarAsync(DatosProducto datos, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        var errores = new ValidationErrors();
        var codigo = TextHelper.Clean(datos.Codigo)?.ToUpperInvariant();
        var descripcion = TextHelper.Clean(datos.Descripcion);
        var unidad = TextHelper.Clean(datos.UnidadMedida)?.ToUpperInvariant();
        var moneda = TextHelper.Clean(datos.Moneda)?.ToUpperInvariant();
        var afectacion = TextHelper.Clean(datos.TipoAfectacionIgv);
        var codigoSunat = TextHelper.Clean(datos.CodigoProductoSunat);

        if (codigo is null || codigo.Length > 30 || !codigo.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.'))
        {
            errores.AddError("codigo", AppResponseMessages.Product.InvalidCode, AppResponseCodes.Messages.Product.InvalidCode);
        }
        if (descripcion is null || descripcion.Length > 500)
        {
            errores.AddError("descripcion", AppResponseMessages.Product.InvalidDescription, AppResponseCodes.Messages.Product.InvalidDescription);
        }
        if (datos.PrecioUnitario < 0 || datos.PrecioUnitario > 9999999999.999999m)
        {
            errores.AddError("precioUnitario", AppResponseMessages.Product.InvalidPrice, AppResponseCodes.Messages.Product.InvalidPrice);
        }
        if (unidad is null || !await catalogos.EsValidoAsync("03", unidad, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errores.AddError("unidadMedida", AppResponseMessages.Product.InvalidUnit, AppResponseCodes.Messages.Product.InvalidUnit);
        }
        if (moneda is null || !await catalogos.EsValidoAsync("02", moneda, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errores.AddError("moneda", AppResponseMessages.Product.InvalidCurrency, AppResponseCodes.Messages.Product.InvalidCurrency);
        }
        if (afectacion is null || !await catalogos.EsValidoAsync("07", afectacion, DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken))
        {
            errores.AddError("tipoAfectacionIgv", AppResponseMessages.Product.InvalidTaxTreatment, AppResponseCodes.Messages.Product.InvalidTaxTreatment);
        }
        if (codigoSunat is not null && (codigoSunat.Length != 8 || !codigoSunat.All(char.IsDigit)))
        {
            errores.AddError("codigoProductoSunat", AppResponseMessages.Product.InvalidSunatCode, AppResponseCodes.Messages.Product.InvalidSunatCode);
        }

        return new ProductoValidado(codigo, descripcion, unidad, datos.PrecioUnitario, moneda, afectacion, datos.AfectoIcbper, codigoSunat, errores);
    }

    private sealed record ProductoValidado(string Codigo, string Descripcion, string UnidadMedida, decimal PrecioUnitario,
        string Moneda, string TipoAfectacionIgv, bool AfectoIcbper, string CodigoProductoSunat,
        IReadOnlyDictionary<string, string> Errores)
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public bool EsValido
        {
            get
            {
                return Errores.Count == 0;
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="producto">Valor de entrada 'producto'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="producto">Valor de entrada 'producto'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ProductoDetalle Mapear(Producto producto)
    {
        return new(producto.IdPublico, producto.Codigo,
        producto.Descripcion, producto.UnidadMedida, producto.PrecioUnitario, producto.Moneda,
        producto.TipoAfectacionIgv, producto.AfectoIcbper, producto.CodigoProductoSunat, producto.Activo);
    }
}