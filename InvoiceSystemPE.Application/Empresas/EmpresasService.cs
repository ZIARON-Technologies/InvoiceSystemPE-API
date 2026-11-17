using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Validacion;

namespace InvoiceSystemPE.Application.Empresas;

/// <summary>Datos de la empresa que se pueden registrar o editar. El RUC no se edita.</summary>
public sealed record DatosEmpresa(
    string Ruc,
    string RazonSocial,
    string NombreComercial,
    string Direccion,
    string Urbanizacion,
    string Ubigeo,
    string Correo,
    string Telefono);

public sealed record EmpresaDetalle(
    Guid IdPublico,
    string Ruc,
    string RazonSocial,
    string NombreComercial,
    string Direccion,
    string Urbanizacion,
    string Ubigeo,
    string Departamento,
    string Provincia,
    string Distrito,
    string Correo,
    string Telefono,
    string Ambiente,
    bool ConfiguracionCompleta);

public interface IEmpresasService
{
    /// <summary>Registra una empresa en la cuenta del usuario, que queda como su administrador.</summary>
    Task<Resultado<EmpresaDetalle>> RegistrarAsync(Guid usuarioIdPublico, DatosEmpresa datos, CancellationToken cancellationToken = default);

    Task<Resultado<EmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    Task<Resultado<EmpresaDetalle>> ActualizarAsync(int empresaId, DatosEmpresa datos, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class EmpresasService(IRepositorioEmpresas empresas, IRepositorioUsuarios usuarios, IUbigeos ubigeos, ISuscripcionesService suscripciones, TimeProvider reloj) : IEmpresasService
{
    public async Task<Resultado<EmpresaDetalle>> RegistrarAsync(Guid usuarioIdPublico, DatosEmpresa datos, CancellationToken cancellationToken = default)
    {
        var ruc = (datos.Ruc ?? string.Empty).Trim();
        var errores = new Dictionary<string, string>();
        if (!Ruc.EsValido(ruc))
        {
            errores["ruc"] = ruc.Length == 11 ? "El RUC no es válido: revisa los dígitos." : "El RUC debe tener 11 dígitos.";
        }

        var (ubigeo, erroresDatos) = await ValidarAsync(datos, cancellationToken);
        foreach (var (campo, mensaje) in erroresDatos)
        {
            errores[campo] = mensaje;
        }

        if (errores.Count > 0)
        {
            return Resultado<EmpresaDetalle>.Invalido(errores);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return Resultado<EmpresaDetalle>.NoEncontrado("No encontramos tu usuario. Vuelve a iniciar sesión.");
        }

        // La empresa va en la cuenta propia del usuario (se crea si la persona entró invitada y no tenía una).
        var cuenta = await empresas.ObtenerCuentaPropiaAsync(usuario.Id, cancellationToken);
        if (cuenta is null)
        {
            cuenta = new Cuenta { Nombre = $"{usuario.Nombres} {usuario.Apellidos}", CorreoContacto = usuario.Correo };
            empresas.AgregarCuenta(cuenta, new CuentaUsuario { Usuario = usuario, UsuarioId = usuario.Id, EsPropietario = true });
        }
        else if (await empresas.ExisteRucEnCuentaAsync(cuenta.Id, ruc, cancellationToken))
        {
            return Resultado<EmpresaDetalle>.Conflicto("Ya registraste una empresa con ese RUC. Búscala en el selector de empresas.");
        }
        else
        {
            var permitido = await suscripciones.PuedeCrearEmpresaAsync(cuenta.Id, cancellationToken);
            if (!permitido.Exito)
            {
                return Resultado<EmpresaDetalle>.Prohibido(permitido.Mensaje);
            }
        }

        PerfilesPredefinidos.Completar(cuenta);
        var administrador = cuenta.Perfiles.First(p => p.EsAdministrador && p.Nombre == Permisos.PerfilAdministrador);

        var empresa = new Empresa { Cuenta = cuenta, Ruc = ruc };
        Aplicar(empresa, datos, ubigeo!);
        empresas.Agregar(empresa, new EmpresaUsuario
        {
            Usuario = usuario,
            UsuarioId = usuario.Id,
            Perfil = administrador,
            UltimoUso = reloj.GetUtcNow().UtcDateTime
        });
        await empresas.GuardarCambiosAsync(cancellationToken);
        return Resultado<EmpresaDetalle>.Ok(Mapear(empresa));
    }

    public async Task<Resultado<EmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        return empresa is null ? Resultado<EmpresaDetalle>.NoEncontrado("No encontramos la empresa.") : Resultado<EmpresaDetalle>.Ok(Mapear(empresa));
    }

    public async Task<Resultado<EmpresaDetalle>> ActualizarAsync(int empresaId, DatosEmpresa datos, CancellationToken cancellationToken = default)
    {
        var (ubigeo, errores) = await ValidarAsync(datos, cancellationToken);
        if (errores.Count > 0)
        {
            return Resultado<EmpresaDetalle>.Invalido(errores);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return Resultado<EmpresaDetalle>.NoEncontrado("No encontramos la empresa.");
        }

        Aplicar(empresa, datos, ubigeo!);
        await empresas.GuardarCambiosAsync(cancellationToken);
        return Resultado<EmpresaDetalle>.Ok(Mapear(empresa));
    }

    private async Task<(Ubigeo Ubigeo, Dictionary<string, string> Errores)> ValidarAsync(DatosEmpresa datos, CancellationToken cancellationToken)
    {
        var errores = new Dictionary<string, string>();
        Requerido(errores, "razonSocial", datos.RazonSocial, 200, "Escribe la razón social (como figura en SUNAT).");
        Opcional(errores, "nombreComercial", datos.NombreComercial, 200);
        Requerido(errores, "direccion", datos.Direccion, 250, "Escribe la dirección del domicilio fiscal.");
        Opcional(errores, "urbanizacion", datos.Urbanizacion, 100);

        var correo = Texto.Limpiar(datos.Correo);
        if (correo is not null && !ReglasCuenta.EsCorreoValido(correo.ToLowerInvariant()))
        {
            errores["correo"] = "Escribe un correo válido. Ejemplo: ventas@empresa.pe";
        }

        var telefono = Texto.Limpiar(datos.Telefono);
        if (telefono is not null && !Texto.EsTelefonoValido(telefono))
        {
            errores["telefono"] = "Escribe solo números (puede empezar con +). Ejemplo: 01 234 5678";
        }

        var codigo = (datos.Ubigeo ?? string.Empty).Trim();
        var ubigeo = codigo.Length == 6 ? await ubigeos.ObtenerAsync(codigo, cancellationToken) : null;
        if (ubigeo is null)
        {
            errores["ubigeo"] = "Elige el distrito del domicilio fiscal.";
        }

        return (ubigeo, errores);
    }

    private static void Requerido(Dictionary<string, string> errores, string campo, string valor, int maximo, string mensaje)
    {
        var limpio = Texto.Limpiar(valor);
        if (limpio is null)
        {
            errores[campo] = mensaje;
        }
        else if (limpio.Length > maximo)
        {
            errores[campo] = $"Máximo {maximo} caracteres.";
        }
    }

    private static void Opcional(Dictionary<string, string> errores, string campo, string valor, int maximo)
    {
        if (Texto.Limpiar(valor) is { Length: var largo } && largo > maximo)
        {
            errores[campo] = $"Máximo {maximo} caracteres.";
        }
    }

    private static void Aplicar(Empresa empresa, DatosEmpresa datos, Ubigeo ubigeo)
    {
        empresa.RazonSocial = Texto.Limpiar(datos.RazonSocial)!;
        empresa.NombreComercial = Texto.Limpiar(datos.NombreComercial);
        empresa.Direccion = Texto.Limpiar(datos.Direccion)!;
        empresa.Urbanizacion = Texto.Limpiar(datos.Urbanizacion);
        empresa.Ubigeo = ubigeo.Codigo;
        empresa.Departamento = ubigeo.Departamento;
        empresa.Provincia = ubigeo.Provincia;
        empresa.Distrito = ubigeo.Distrito;
        empresa.Correo = Texto.Limpiar(datos.Correo)?.ToLowerInvariant();
        empresa.Telefono = Texto.Limpiar(datos.Telefono);
    }

    private static EmpresaDetalle Mapear(Empresa e) => new(
        e.IdPublico, e.Ruc, e.RazonSocial, e.NombreComercial, e.Direccion, e.Urbanizacion, e.Ubigeo,
        e.Departamento, e.Provincia, e.Distrito, e.Correo, e.Telefono, e.Ambiente.ToString(), e.ConfiguracionCompleta);
}