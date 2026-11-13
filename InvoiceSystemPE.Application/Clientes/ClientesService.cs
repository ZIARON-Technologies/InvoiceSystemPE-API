using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Clientes;

public sealed record DatosCliente(
    string? TipoDocumento,
    string? NumeroDocumento,
    string? Nombre,
    string? Direccion,
    string? Correo,
    string? Telefono);

public sealed record ClienteDetalle(
    Guid IdPublico,
    string TipoDocumento,
    string NumeroDocumento,
    string Nombre,
    string? Direccion,
    string? Correo,
    string? Telefono,
    bool Activo);

/// <summary>De dónde salieron los datos de una consulta de documento.</summary>
public enum OrigenConsulta
{
    /// <summary>Cliente ya registrado en la empresa (por ejemplo, de una venta anterior).</summary>
    Cliente = 1,

    /// <summary>Padrón de SUNAT (RUC).</summary>
    Sunat,

    /// <summary>RENIEC (DNI).</summary>
    Reniec
}

/// <summary>Resultado de buscar un cliente por su documento al emitir.</summary>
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
    string? Direccion,
    string? Correo,
    string? Aviso);

/// <summary>Clientes de la empresa activa.</summary>
public interface IClientesService
{
    /// <summary>
    /// Busca un documento para completar el cliente al emitir: primero entre los clientes de la empresa y, si no
    /// está, en SUNAT (RUC) o RENIEC (DNI). 404 si no se encontró en ninguna parte (el usuario escribe los datos).
    /// </summary>
    Task<Resultado<ConsultaDocumento>> ConsultarDocumentoAsync(string? tipoDocumento, string? numero, CancellationToken cancellationToken = default);

    Task<Pagina<ClienteDetalle>> BuscarAsync(string? texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default);
    /// <summary>Activa o desactiva. Un cliente desactivado no aparece al emitir, pero se conserva su historial.</summary>
    Task<Resultado<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ClientesService(IRepositorioClientes clientes, IConsultaDocumentos consulta) : IClientesService
{
    private const int TamanoMaximo = 100;

    /// <inheritdoc />
    public async Task<Resultado<ConsultaDocumento>> ConsultarDocumentoAsync(string? tipoDocumento, string? numero, CancellationToken cancellationToken = default)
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

    /// <summary>Un RUC que no está activo o habido puede dar problemas al emitir factura: se avisa, sin bloquear.</summary>
    private static string? Aviso(DatosDocumento datos)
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

    private static string? Recortar(string? texto, int largo) => texto is null || texto.Length <= largo ? texto : texto[..largo];
    private const string NoEncontrado = "No encontramos el cliente.";

    public async Task<Pagina<ClienteDetalle>> BuscarAsync(string? texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await clientes.BuscarAsync(Texto.Limpiar(texto), incluirInactivos, pagina, tamano, cancellationToken);
        return new Pagina<ClienteDetalle>(items.Select(Mapear).ToList(), total, pagina, tamano);
    }

    public async Task<Resultado<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerAsync(idPublico, cancellationToken);
        return cliente is null ? Resultado<ClienteDetalle>.NoEncontrado(NoEncontrado) : Resultado<ClienteDetalle>.Ok(Mapear(cliente));
    }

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
        else if (nombre.Length > 200)
        {
            errores["nombre"] = "Máximo 200 caracteres.";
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

    private sealed record DatosValidos(string TipoDocumento, string NumeroDocumento, string Nombre, string? Direccion, string? Correo, string? Telefono);

    private static void Aplicar(Cliente cliente, DatosValidos d)
    {
        cliente.TipoDocumentoIdentidad = d.TipoDocumento;
        cliente.NumeroDocumento = d.NumeroDocumento;
        cliente.Nombre = d.Nombre;
        cliente.Direccion = d.Direccion;
        cliente.Correo = d.Correo;
        cliente.Telefono = d.Telefono;
    }

    private static ClienteDetalle Mapear(Cliente c) =>
        new(c.IdPublico, c.TipoDocumentoIdentidad, c.NumeroDocumento, c.Nombre, c.Direccion, c.Correo, c.Telefono, c.Activo);
}