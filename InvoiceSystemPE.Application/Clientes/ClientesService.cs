using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Clientes;

public sealed record DatosCliente(
    string TipoDocumento,
    string NumeroDocumento,
    string Nombre,
    string Direccion,
    string Correo,
    string Telefono);

public sealed record ClienteDetalle(
    Guid IdPublico,
    string TipoDocumento,
    string NumeroDocumento,
    string Nombre,
    string Direccion,
    string Correo,
    string Telefono,
    bool Activo);

/// <summary>
/// De dónde salieron los datos de una consulta de documento.
/// </summary>
public enum OrigenConsulta
{
    /// <summary>
    /// Cliente ya registrado en la empresa (por ejemplo, de una venta anterior).
    /// </summary>
    Cliente = 1,

    /// <summary>
    /// Padrón de SUNAT (RUC).
    /// </summary>
    Sunat,

    /// <summary>
    /// RENIEC (DNI).
    /// </summary>
    Reniec
}

/// <summary>
/// Resultado de buscar un cliente por su documento al emitir.
/// </summary>
/// <param name="Origen">Si es un cliente registrado o un dato del padrón público.</param>
/// <param name="IdPublico">Cliente registrado; <c>null</c> si los datos vienen de SUNAT o RENIEC.</param>
/// <param name="TipoDocumento">Catálogo 06.</param>
/// <param name="NumeroDocumento">Número limpio.</param>
/// <param name="Nombre">Nombre o razón social.</param>
/// <param name="Direccion">Dirección, si se conoce.</param>
/// <param name="Correo">Correo (solo clientes registrados).</param>
/// <param name="Aviso">Advertencia para el usuario (por ejemplo, RUC dado de baja o no habido), o <c>null</c>.</param>
public sealed record ConsultaDocumento(
    OrigenConsulta Origen,
    Guid? IdPublico,
    string TipoDocumento,
    string NumeroDocumento,
    string Nombre,
    string Direccion,
    string Correo,
    string Aviso);

/// <summary>
/// Clientes de la empresa activa.
/// </summary>
public interface IClientesService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    ApiResponse<IReadOnlyList<OpcionCatalogo>> TiposDocumento();

    /// <summary>
    /// Busca un documento para completar el cliente al emitir: primero entre los clientes de la empresa y, si no
    /// está, en SUNAT (RUC) o RENIEC (DNI). 404 si no se encontró en ninguna parte (el usuario escribe los datos).
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ConsultaDocumento>> ConsultarDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Pagina<ClienteDetalle>>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva. Un cliente desactivado no aparece al emitir, pero se conserva su historial.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ClientesService(IRepositorioClientes clientes, IConsultaDocumentos consulta, IRegistroAuditoria auditoria) : IClientesService
{
    /// <inheritdoc />
    public ApiResponse<IReadOnlyList<OpcionCatalogo>> TiposDocumento()
    {
        return ApiResponse<IReadOnlyList<OpcionCatalogo>>.Ok([.. ReglasCliente.TiposDocumento.Select(t => new OpcionCatalogo(t.Key, t.Value))], AppResponseMessages.Operations.DocumentTypesListed, AppResponseCodes.Messages.Operations.DocumentTypesListed);
    }


    /// <summary>
    /// Define el valor constante TamanoMaximo.
    /// </summary>
    private const int TamanoMaximo = 100;

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>

    /// <inheritdoc />
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ConsultaDocumento>> ConsultarDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
    {
        var tipo = (tipoDocumento ?? string.Empty).Trim();
        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            return ApiResponse<ConsultaDocumento>.Invalid("tipoDocumento", AppResponseMessages.Customer.ChooseDocumentType, AppResponseCodes.Messages.Customer.ChooseDocumentType);
        }

        var (limpio, error) = ReglasCliente.ValidarDocumento(tipo, numero);
        if (error is not null)
        {
            return ApiResponse<ConsultaDocumento>.Invalid("numeroDocumento", error, ReglasCliente.CodigoError(error));
        }

        var registrado = await clientes.ObtenerPorDocumentoAsync(tipo, limpio, cancellationToken);
        if (registrado is not null)
        {
            return ApiResponse<ConsultaDocumento>.Ok(new ConsultaDocumento(OrigenConsulta.Cliente, registrado.IdPublico, tipo, limpio,
                registrado.Nombre, registrado.Direccion, registrado.Correo, registrado.Activo ? null : AppResponseMessages.Customer.Inactive), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
        }

        var externo = await consulta.ConsultarAsync(tipo, limpio, cancellationToken);
        if (externo is null)
        {
            return ApiResponse<ConsultaDocumento>.NotFound(AppResponseMessages.Customer.DocumentNotFound, AppResponseCodes.Messages.Customer.DocumentNotFound);
        }

        return ApiResponse<ConsultaDocumento>.Ok(new ConsultaDocumento(tipo == "6" ? OrigenConsulta.Sunat : OrigenConsulta.Reniec, null, tipo, limpio,
            Recortar(externo.Nombre, 200), Recortar(externo.Direccion, 250), null, Aviso(externo)), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
    }

    /// <summary>
    /// Un RUC que no está activo o habido puede dar problemas al emitir factura: se avisa, sin bloquear.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Aviso(DatosDocumento datos)
    {
        var problemas = new List<string>();
        if (datos.Estado is { } estado && !estado.Equals("ACTIVO", StringComparison.OrdinalIgnoreCase))
        {
            problemas.Add(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.TaxStatus, estado));
        }

        if (datos.Condicion is { } condicion && !condicion.Equals("HABIDO", StringComparison.OrdinalIgnoreCase))
        {
            problemas.Add(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.TaxCondition, condicion));
        }

        return problemas.Count == 0 ? null : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.RucWarning, string.Join(" y ", problemas));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="largo">Valor de entrada 'largo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Recortar(string texto, int largo)
    {
        return texto is null || texto.Length <= largo ? texto : texto[..largo];
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Pagina<ClienteDetalle>>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await clientes.BuscarAsync(TextHelper.Clean(texto), incluirInactivos, pagina, tamano, cancellationToken);

        return ApiResponse<Pagina<ClienteDetalle>>.Ok(new Pagina<ClienteDetalle>([.. items.Select(Mapear)], total, pagina, tamano), AppResponseMessages.Operations.CustomersListed, AppResponseCodes.Messages.Operations.CustomersListed);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);

        return cliente is null ? ApiResponse<ClienteDetalle>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound) : ApiResponse<ClienteDetalle>.Ok(Mapear(cliente), AppResponseMessages.Operations.CustomerRetrieved, AppResponseCodes.Messages.Operations.CustomerRetrieved);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default)
    {
        var (validos, errores) = Validar(datos);
        if (errores.Count > 0)
        {
            return ApiResponse<ClienteDetalle>.Invalid(errores);
        }

        if (await clientes.ExisteDocumentoAsync(validos.TipoDocumento, validos.NumeroDocumento, null, cancellationToken))
        {
            return ApiResponse<ClienteDetalle>.Conflict(AppResponseMessages.Customer.DocumentExists, AppResponseCodes.Messages.Customer.DocumentExists);
        }

        var cliente = new Cliente { EmpresaId = empresaId };
        Aplicar(cliente, validos);
        clientes.Agregar(cliente);
        await clientes.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ClienteCreado, empresaId, nameof(Cliente), cliente.IdPublico.ToString(), Resumen(cliente), cancellationToken);

        return ApiResponse<ClienteDetalle>.Ok(Mapear(cliente), AppResponseMessages.Operations.CustomerCreated, AppResponseCodes.Messages.Operations.CustomerCreated);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default)
    {
        var (validos, errores) = Validar(datos);
        if (errores.Count > 0)
        {
            return ApiResponse<ClienteDetalle>.Invalid(errores);
        }

        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);
        if (cliente is null)
        {
            return ApiResponse<ClienteDetalle>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        }

        if (await clientes.ExisteDocumentoAsync(validos.TipoDocumento, validos.NumeroDocumento, cliente.Id, cancellationToken))
        {
            return ApiResponse<ClienteDetalle>.Conflict(AppResponseMessages.Customer.OtherDocumentExists, AppResponseCodes.Messages.Customer.OtherDocumentExists);
        }

        Aplicar(cliente, validos);
        await clientes.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ClienteActualizado, cliente.EmpresaId, nameof(Cliente), cliente.IdPublico.ToString(), Resumen(cliente), cancellationToken);

        return ApiResponse<ClienteDetalle>.Ok(Mapear(cliente), AppResponseMessages.Operations.CustomerUpdated, AppResponseCodes.Messages.Operations.CustomerUpdated);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);
        if (cliente is null)
        {
            return ApiResponse<ClienteDetalle>.NotFound(AppResponseMessages.Customer.NotFound, AppResponseCodes.Messages.Customer.NotFound);
        }

        cliente.Activo = activo;
        await clientes.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ClienteEstadoCambiado, cliente.EmpresaId, nameof(Cliente), cliente.IdPublico.ToString(), new { cliente.Nombre, cliente.NumeroDocumento, Activo = activo }, cancellationToken);

        return ApiResponse<ClienteDetalle>.Ok(Mapear(cliente), AppResponseMessages.Operations.CustomerStatusUpdated, AppResponseCodes.Messages.Operations.CustomerStatusUpdated);
    }

    /// <summary>Lo que se guarda en la actividad: a quién se refiere, sin más datos personales.</summary>
    /// <param name="cliente">Cliente.</param>
    /// <returns>Nombre y documento.</returns>
    private static object Resumen(Cliente cliente)
    {
        return new { cliente.Nombre, cliente.NumeroDocumento };
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (DatosValidos Datos, ValidationErrors Errores) Validar(DatosCliente datos)
    {
        var errores = new ValidationErrors();
        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        var numero = string.Empty;
        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            errores.SetError("tipoDocumento", AppResponseMessages.Customer.ChooseDocumentType, AppResponseCodes.Messages.Customer.ChooseDocumentType);
        }
        else
        {
            (numero, var error) = ReglasCliente.ValidarDocumento(tipo, datos.NumeroDocumento);
            if (error is not null)
            {
                errores.SetError("numeroDocumento", error, ReglasCliente.CodigoError(error));
            }
        }

        var nombre = TextHelper.Clean(datos.Nombre);
        if (nombre is null)
        {
            errores.SetError("nombre", tipo == Common.Catalogs.TipoDocumentoIdentidad.Ruc ? AppResponseMessages.Customer.BusinessNameRequired : AppResponseMessages.Customer.FullNameRequired,
                tipo == Common.Catalogs.TipoDocumentoIdentidad.Ruc ? AppResponseCodes.Messages.Customer.BusinessNameRequired : AppResponseCodes.Messages.Customer.FullNameRequired);
        }
        else
        {
            if (nombre.Length > 200)
            {
                errores.SetError("nombre", AppResponseMessages.Customer.Maximum200Characters, AppResponseCodes.Messages.Customer.Maximum200Characters);
            }
        }
        var direccion = TextHelper.Clean(datos.Direccion);
        if (direccion is { Length: > 250 })
        {
            errores.SetError("direccion", AppResponseMessages.Customer.Maximum250Characters, AppResponseCodes.Messages.Customer.Maximum250Characters);
        }

        var correo = TextHelper.Clean(datos.Correo)?.ToLowerInvariant();
        if (correo is not null && !ReglasCuenta.EsCorreoValido(correo))
        {
            errores.SetError("correo", AppResponseMessages.Customer.InvalidEmail, AppResponseCodes.Messages.Customer.InvalidEmail);
        }

        var telefono = TextHelper.Clean(datos.Telefono);
        if (telefono is not null && !TextHelper.IsValidPhone(telefono))
        {
            errores.SetError("telefono", AppResponseMessages.Customer.InvalidPhone, AppResponseCodes.Messages.Customer.InvalidPhone);
        }

        return (new DatosValidos(tipo, numero, nombre ?? string.Empty, direccion, correo, telefono), errores);
    }

    private sealed record DatosValidos(string TipoDocumento, string NumeroDocumento, string Nombre, string Direccion, string Correo, string Telefono);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="d">Valor de entrada 'd'.</param>
    private static void Aplicar(Cliente cliente, DatosValidos d)
    {
        cliente.TipoDocumentoIdentidad = d.TipoDocumento;
        cliente.NumeroDocumento = d.NumeroDocumento;
        cliente.Nombre = d.Nombre;
        cliente.Direccion = d.Direccion;
        cliente.Correo = d.Correo;
        cliente.Telefono = d.Telefono;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ClienteDetalle Mapear(Cliente c)
    {
        return new(c.IdPublico, c.TipoDocumentoIdentidad, c.NumeroDocumento, c.Nombre, c.Direccion, c.Correo, c.Telefono, c.Activo);
    }
}