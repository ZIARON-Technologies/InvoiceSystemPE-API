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
    /// <summary>
    /// Busca un documento para completar el cliente al emitir: primero entre los clientes de la empresa y, si no
    /// está, en SUNAT (RUC) o RENIEC (DNI). 404 si no se encontró en ninguna parte (el usuario escribe los datos).
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ConsultaDocumento>> ConsultarDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Pagina<ClienteDetalle>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva. Un cliente desactivado no aparece al emitir, pero se conserva su historial.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ClientesService(IRepositorioClientes clientes, IConsultaDocumentos consulta) : IClientesService
{

    /// <summary>
    /// Define el valor constante TamanoMaximo.
    /// </summary>
    private const int TamanoMaximo = 100;

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>
    private const string NoEncontrado = "No encontramos el cliente.";

    /// <inheritdoc />
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ConsultaDocumento>> ConsultarDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
    {
        var tipo = (tipoDocumento ?? string.Empty).Trim();
        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            return Resultado<ConsultaDocumento>.Invalido("tipoDocumento", "Elige el tipo de documento.");
        }

        var (limpio, error) = ReglasCliente.ValidarDocumento(tipo, numero);
        if (error is not null)
        {
            return Resultado<ConsultaDocumento>.Invalido("numeroDocumento", error);
        }

        var registrado = await clientes.ObtenerPorDocumentoAsync(tipo, limpio, cancellationToken);
        if (registrado is not null)
        {
            return Resultado<ConsultaDocumento>.Ok(new ConsultaDocumento(OrigenConsulta.Cliente, registrado.IdPublico, tipo, limpio,
                registrado.Nombre, registrado.Direccion, registrado.Correo, registrado.Activo ? null : "Este cliente está desactivado."));
        }

        var externo = await consulta.ConsultarAsync(tipo, limpio, cancellationToken);
        if (externo is null)
        {
            return Resultado<ConsultaDocumento>.NoEncontrado("No encontramos ese documento. Escribe el nombre del cliente.");
        }

        return Resultado<ConsultaDocumento>.Ok(new ConsultaDocumento(tipo == "6" ? OrigenConsulta.Sunat : OrigenConsulta.Reniec, null, tipo, limpio,
            Recortar(externo.Nombre, 200)!, Recortar(externo.Direccion, 250), null, Aviso(externo)));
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
            problemas.Add($"estado {estado}");
        }

        if (datos.Condicion is { } condicion && !condicion.Equals("HABIDO", StringComparison.OrdinalIgnoreCase))
        {
            problemas.Add($"condición {condicion}");
        }

        return problemas.Count == 0 ? null : $"Según SUNAT, este RUC está con {string.Join(" y ", problemas)}.";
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
    public async Task<Pagina<ClienteDetalle>> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await clientes.BuscarAsync(Texto.Limpiar(texto), incluirInactivos, pagina, tamano, cancellationToken);

        return new Pagina<ClienteDetalle>(items.Select(Mapear).ToList(), total, pagina, tamano);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);

        return cliente is null ? Resultado<ClienteDetalle>.NoEncontrado(NoEncontrado) : Resultado<ClienteDetalle>.Ok(Mapear(cliente));
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default)
    {
        var (validos, errores) = Validar(datos);
        if (errores.Count > 0)
        {
            return Resultado<ClienteDetalle>.Invalido(errores);
        }

        if (await clientes.ExisteDocumentoAsync(validos.TipoDocumento, validos.NumeroDocumento, null, cancellationToken))
        {
            return Resultado<ClienteDetalle>.Conflicto("Ya tienes un cliente con ese documento.");
        }

        var cliente = new Cliente { EmpresaId = empresaId };
        Aplicar(cliente, validos);
        clientes.Agregar(cliente);
        await clientes.GuardarCambiosAsync(cancellationToken);

        return Resultado<ClienteDetalle>.Ok(Mapear(cliente));
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default)
    {
        var (validos, errores) = Validar(datos);
        if (errores.Count > 0)
        {
            return Resultado<ClienteDetalle>.Invalido(errores);
        }

        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);
        if (cliente is null)
        {
            return Resultado<ClienteDetalle>.NoEncontrado(NoEncontrado);
        }

        if (await clientes.ExisteDocumentoAsync(validos.TipoDocumento, validos.NumeroDocumento, cliente.Id, cancellationToken))
        {
            return Resultado<ClienteDetalle>.Conflicto("Ya tienes otro cliente con ese documento.");
        }

        Aplicar(cliente, validos);
        await clientes.GuardarCambiosAsync(cancellationToken);

        return Resultado<ClienteDetalle>.Ok(Mapear(cliente));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="activo">Valor de entrada 'activo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);
        if (cliente is null)
        {
            return Resultado<ClienteDetalle>.NoEncontrado(NoEncontrado);
        }

        cliente.Activo = activo;
        await clientes.GuardarCambiosAsync(cancellationToken);

        return Resultado<ClienteDetalle>.Ok(Mapear(cliente));
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (DatosValidos Datos, Dictionary<string, string> Errores) Validar(DatosCliente datos)
    {
        var errores = new Dictionary<string, string>();
        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        var numero = string.Empty;
        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            errores["tipoDocumento"] = "Elige el tipo de documento.";
        }
        else
        {
            (numero, var error) = ReglasCliente.ValidarDocumento(tipo, datos.NumeroDocumento);
            if (error is not null)
            {
                errores["numeroDocumento"] = error;
            }
        }

        var nombre = Texto.Limpiar(datos.Nombre);
        if (nombre is null)
        {
            errores["nombre"] = tipo == Common.Catalogs.TipoDocumentoIdentidad.Ruc ? "Escribe la razón social." : "Escribe el nombre completo.";
        }
        else
        {
            if (nombre.Length > 200)
            {
                errores["nombre"] = "Máximo 200 caracteres.";
            }
        }
        var direccion = Texto.Limpiar(datos.Direccion);
        if (direccion is { Length: > 250 })
        {
            errores["direccion"] = "Máximo 250 caracteres.";
        }

        var correo = Texto.Limpiar(datos.Correo)?.ToLowerInvariant();
        if (correo is not null && !ReglasCuenta.EsCorreoValido(correo))
        {
            errores["correo"] = "Escribe un correo válido. Ejemplo: compras@cliente.pe";
        }

        var telefono = Texto.Limpiar(datos.Telefono);
        if (telefono is not null && !Texto.EsTelefonoValido(telefono))
        {
            errores["telefono"] = "Escribe solo números (puede empezar con +).";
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