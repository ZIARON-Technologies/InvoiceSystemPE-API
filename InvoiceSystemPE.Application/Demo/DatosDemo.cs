using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Demo;

/// <summary>
/// Arma los datos ficticios de una demo nueva: un visitante, su cuenta demo y una empresa de ejemplo en ambiente beta,
/// con series, productos y un cliente para emitir de inmediato. Cada visitante tiene los suyos (nadie ve los de otro).
/// </summary>
public static class DatosDemo
{
    /// <summary>Dominio reservado para pruebas (RFC 2606): los correos de la demo nunca existen.</summary>
    private const string DominioDemo = "demo.invalid";

    /// <summary>Crea el visitante y su cuenta demo (aún sin guardar).</summary>
    /// <param name="opciones">Opciones de la demo.</param>
    /// <param name="hashClave">Hash de una contraseña aleatoria que nadie conoce (el visitante entra sin contraseña).</param>
    /// <param name="ahora">Momento actual (UTC).</param>
    /// <returns>El usuario y la cuenta con su empresa, series, productos y cliente.</returns>
    public static (Usuario Usuario, Cuenta Cuenta, IReadOnlyList<Producto> Productos, IReadOnlyList<Cliente> Clientes) Crear(OpcionesDemo opciones, string hashClave, DateTime ahora)
    {
        var correo = $"demo-{Guid.NewGuid():N}@{DominioDemo}";
        var usuario = new Usuario
        {
            Correo = correo,
            Nombres = "Visitante",
            Apellidos = "Demo",
            PasswordHash = hashClave,
            CorreoConfirmado = true,
            UltimoAcceso = ahora
        };
        var cuenta = new Cuenta
        {
            Nombre = "Demo",
            CorreoContacto = correo,
            EsDemo = true,
            DemoExpira = ahora.AddHours(opciones.HorasVigencia),
            Perfiles = PerfilesPredefinidos.Crear(),
            Suscripciones = [new Suscripcion { PlanId = 1, Estado = EstadoSuscripcion.Prueba, FechaInicio = ahora, FinPrueba = ahora.AddHours(opciones.HorasVigencia), LimitePruebaComprobantes = opciones.MaximoComprobantes }]
        };
        var empresa = new Empresa
        {
            Cuenta = cuenta,
            Ruc = opciones.Ruc,
            RazonSocial = "EMPRESA DE DEMOSTRACIÓN S.A.C.",
            NombreComercial = "Demo",
            Direccion = "Av. Demostración 123",
            Ubigeo = "150101",
            Departamento = "LIMA",
            Provincia = "LIMA",
            Distrito = "LIMA",
            Ambiente = AmbienteSunat.Beta,
            ConfiguracionCompleta = true,
            Series =
            [
                new Serie { TipoDocumento = TipoDocumento.Factura, Codigo = "F001" },
                new Serie { TipoDocumento = TipoDocumento.Boleta, Codigo = "B001" }
            ]
        };
        cuenta.Empresas.Add(empresa);
        var administrador = cuenta.Perfiles.First(p => p.EsAdministrador && p.Nombre == Permisos.PerfilAdministrador);
        empresa.Usuarios.Add(new EmpresaUsuario { Empresa = empresa, Usuario = usuario, Perfil = administrador, UltimoUso = ahora });

        IReadOnlyList<Producto> productos =
        [
            new Producto { Empresa = empresa, Codigo = "P001", Descripcion = "Polo de algodón", UnidadMedida = UnidadMedida.Unidad, PrecioUnitario = 45.00m },
            new Producto { Empresa = empresa, Codigo = "P002", Descripcion = "Gorra bordada", UnidadMedida = UnidadMedida.Unidad, PrecioUnitario = 30.00m },
            new Producto { Empresa = empresa, Codigo = "S001", Descripcion = "Servicio de diseño", UnidadMedida = UnidadMedida.Servicio, PrecioUnitario = 150.00m }
        ];
        IReadOnlyList<Cliente> clientes =
        [
            new Cliente { Empresa = empresa, TipoDocumentoIdentidad = TipoDocumentoIdentidad.Dni, NumeroDocumento = "00000001", Nombre = "CLIENTE DE DEMOSTRACIÓN" }
        ];

        return (usuario, cuenta, productos, clientes);
    }

    /// <summary>Hash de una contraseña aleatoria: el visitante entra sin contraseña y nadie podrá adivinarla.</summary>
    /// <param name="hasher">Generador de hash.</param>
    /// <returns>El hash.</returns>
    public static string HashSinClave(IHasherClave hasher)
    {
        return hasher.Generar(TokensUnSoloUso.Generar());
    }
}