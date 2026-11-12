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

/// <summary>Clientes de la empresa activa.</summary>
public interface IClientesService
{
    Task<Pagina<ClienteDetalle>> BuscarAsync(string? texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> CrearAsync(int empresaId, DatosCliente datos, CancellationToken cancellationToken = default);
    Task<Resultado<ClienteDetalle>> ActualizarAsync(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken = default);
    /// <summary>Activa o desactiva. Un cliente desactivado no aparece al emitir, pero se conserva su historial.</summary>
    Task<Resultado<ClienteDetalle>> CambiarEstadoAsync(Guid idPublico, bool activo, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ClientesService(IRepositorioClientes clientes) : IClientesService
{
    private const int TamanoMaximo = 100;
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