using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Empresas;

/// <summary>Logo de la empresa en Base64, para subirlo o mostrarlo.</summary>
/// <param name="ContenidoBase64">Imagen PNG o JPG en Base64; vacío o <c>null</c> al consultar si no tiene.</param>
public sealed record LogoEmpresa(string ContenidoBase64)
{
    /// <summary>Tipo de la imagen ("image/png" o "image/jpeg"), para mostrarla.</summary>
    public string TipoContenido { get; init; }
}

/// <summary>Logo de la empresa activa: se muestra en el PDF A4 y en el ticket.</summary>
public interface ILogoEmpresaService
{
    /// <summary>Logo actual; con contenido vacío si la empresa no tiene.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El logo.</returns>
    Task<ApiResponse<LogoEmpresa>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Guarda (o reemplaza) el logo.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="logo">Imagen PNG o JPG en Base64, de hasta 500 KB.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El logo guardado.</returns>
    Task<ApiResponse<LogoEmpresa>> GuardarAsync(int empresaId, LogoEmpresa logo, CancellationToken cancellationToken = default);

    /// <summary>Quita el logo: los PDF salen sin él.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> al quitarlo.</returns>
    Task<ApiResponse<bool>> QuitarAsync(int empresaId, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class LogoEmpresaService(IRepositorioEmpresas empresas, IAlmacenamientoArchivos almacenamiento, IRegistroAuditoria auditoria) : ILogoEmpresaService
{
    /// <summary>Tamaño máximo del logo (suficiente para una imagen nítida en el PDF).</summary>
    public const int TamanoMaximo = 500 * 1024;

    /// <inheritdoc />
    public async Task<ApiResponse<LogoEmpresa>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<LogoEmpresa>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        var contenido = await LeerAsync(almacenamiento, empresa, cancellationToken);
        var logo = contenido is null
            ? new LogoEmpresa(null)
            : new LogoEmpresa(Convert.ToBase64String(contenido)) { TipoContenido = TipoImagen(contenido) };

        return ApiResponse<LogoEmpresa>.Ok(logo, AppResponseMessages.Operations.CompanyLogoRetrieved, AppResponseCodes.Messages.Operations.CompanyLogoRetrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LogoEmpresa>> GuardarAsync(int empresaId, LogoEmpresa logo, CancellationToken cancellationToken = default)
    {
        byte[] contenido;
        try
        {
            contenido = Convert.FromBase64String(logo?.ContenidoBase64 ?? string.Empty);
        }
        catch (FormatException)
        {
            contenido = [];
        }

        var tipo = TipoImagen(contenido);
        if (contenido.Length == 0 || contenido.Length > TamanoMaximo || tipo is null)
        {
            return ApiResponse<LogoEmpresa>.Invalid("contenidoBase64", AppResponseMessages.BusinessErrors.Validation139, AppResponseCodes.Messages.BusinessErrors.Validation139);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<LogoEmpresa>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        // Un nombre nuevo por logo: el anterior deja de usarse y los PDF nunca mezclan uno viejo en caché.
        var ruta = $"{empresa.Ruc}/logo/logo-{Guid.NewGuid():N}{(tipo == "image/png" ? ".png" : ".jpg")}";
        await almacenamiento.GuardarAsync(ruta, contenido, cancellationToken);
        empresa.LogoRuta = ruta;
        await empresas.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.EmpresaLogoActualizado, empresaId, nameof(Empresa), empresa.IdPublico.ToString(), new { Tamano = contenido.Length }, cancellationToken);

        return ApiResponse<LogoEmpresa>.Ok(new LogoEmpresa(logo.ContenidoBase64) { TipoContenido = tipo }, AppResponseMessages.Operations.CompanyLogoUpdated, AppResponseCodes.Messages.Operations.CompanyLogoUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> QuitarAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        if (empresa.LogoRuta is not null)
        {
            empresa.LogoRuta = null;
            await empresas.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.EmpresaLogoActualizado, empresaId, nameof(Empresa), empresa.IdPublico.ToString(), new { Quitado = true }, cancellationToken);
        }

        return ApiResponse<bool>.Ok(true, AppResponseMessages.Operations.CompanyLogoUpdated, AppResponseCodes.Messages.Operations.CompanyLogoUpdated);
    }

    /// <summary>Logo de la empresa para el PDF; <c>null</c> si no tiene o no se puede leer.</summary>
    /// <param name="almacenamiento">Almacenamiento de archivos.</param>
    /// <param name="empresa">Empresa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los bytes de la imagen o <c>null</c>.</returns>
    public static async Task<byte[]> LeerAsync(IAlmacenamientoArchivos almacenamiento, Empresa empresa, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(empresa?.LogoRuta))
        {
            return null;
        }

        var contenido = await almacenamiento.LeerAsync(empresa.LogoRuta, cancellationToken);
        return TipoImagen(contenido) is null ? null : contenido;
    }

    /// <summary>Reconoce PNG y JPG por su firma (no por el nombre del archivo).</summary>
    /// <param name="contenido">Bytes del archivo.</param>
    /// <returns>"image/png", "image/jpeg" o <c>null</c>.</returns>
    private static string TipoImagen(byte[] contenido)
    {
        if (contenido is null || contenido.Length < 8)
        {
            return null;
        }

        if (contenido[0] == 0x89 && contenido[1] == 0x50 && contenido[2] == 0x4E && contenido[3] == 0x47)
        {
            return "image/png";
        }

        return contenido[0] == 0xFF && contenido[1] == 0xD8 && contenido[2] == 0xFF ? "image/jpeg" : null;
    }
}