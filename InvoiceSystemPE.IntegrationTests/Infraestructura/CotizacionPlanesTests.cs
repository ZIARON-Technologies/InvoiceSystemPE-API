using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Consulta de planes con repositorios y modelo EF reales en memoria.</summary>
[TestFixture]
public sealed partial class CotizacionPlanesTests
{
    private static readonly Guid DestinoPrueba = Guid.NewGuid();

    private sealed class ClienteAuditoriaFalso : IClienteActual
    {
        /// <inheritdoc />
        public string Ip
        {
            get
            {
                return "203.0.113.7";
            }
        }

        /// <inheritdoc />
        public string Navegador
        {
            get
            {
                return null;
            }
        }
    }

    private sealed class EventoCargoFalso(string tipo = "charge.creation.succeeded") : IPasarelaEventos
    {
        public Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(tipo.StartsWith("refund.", StringComparison.Ordinal)
                ? new EventoPasarela(id, tipo, "ref_test_123", "chr_test_123")
                : new EventoPasarela(id, tipo, "chr_test_123"));
        }
    }

    private sealed class PasarelaCargosFalsa : IPasarelaCargos
    {
        public int Llamadas { get; private set; }
        public bool FallaDespuesCrear { get; init; }
        public bool EnDisputa { get; init; }
        public CargoPasarela Cargo { get; private set; }

        public void ActualizarCargo(CargoPasarela cargo)
        {
            Cargo = cargo;
        }

        public bool Disponible()
        {
            return true;
        }

        public Task<CargoPasarela> CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            var centimos = (long)(solicitud.Importe * 100);
            Cargo = new CargoPasarela("chr_test_123", centimos, centimos, "PEN", solicitud.OrdenId, true, true, EnDisputa, 0);
            if (FallaDespuesCrear)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(Cargo);
        }

        public Task<CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Cargo);
        }
    }

    private sealed class PasarelaCargos3DSFalsa : IPasarelaCargos
    {
        public int Creaciones { get; private set; }
        public int Continuaciones { get; private set; }
        public bool FallaContinuacion { get; init; }
        public bool ContratoConfigurado { get; init; } = true;
        private CargoPasarela cargo;

        public bool Disponible()
        {
            return true;
        }

        public bool AutenticacionDisponible()
        {
            return ContratoConfigurado;
        }

        public Task<CargoPasarela> CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Creaciones++;
            throw new DesafioAutenticacionException();
        }

        public Task<CargoPasarela> ContinuarAsync(SolicitudCargoPasarela solicitud, DatosAutenticacion3DS autenticacion, CancellationToken cancellationToken = default)
        {
            Continuaciones++;
            var centimos = (long)(solicitud.Importe * 100);
            cargo = new CargoPasarela("chr_test_3ds", centimos, centimos, "PEN", solicitud.OrdenId, true, true, false, 0);
            if (FallaContinuacion)
            {
                throw new HttpRequestException("Respuesta de prueba perdida.");
            }

            return Task.FromResult(cargo);
        }

        public Task<CargoPasarela> ConsultarAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(cargo);
        }
    }

    private sealed class AnalizadorFalso(ResultadoAnalisisArchivo resultado = ResultadoAnalisisArchivo.SinDetecciones) : IAnalizadorArchivos
    {
        public bool EstaConfigurado()
        {
            return resultado != ResultadoAnalisisArchivo.NoDisponible;
        }

        public Task<ResultadoAnalisisArchivo> AnalizarAsync(byte[] contenido, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(resultado);
        }
    }

    private sealed class AlmacenVouchersFalso : IAlmacenamientoArchivos
    {
        public Dictionary<string, byte[]> Archivos { get; } = [];

        public Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
        {
            Archivos[ruta] = contenido;
            return Task.CompletedTask;
        }

        public Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Archivos.GetValueOrDefault(ruta));
        }
    }

    private sealed class AuditoriaFalsa : IRegistroAuditoria
    {
        public List<Auditoria> Registros { get; } = [];

        public Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
        {
            Registros.Add(auditoria);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return ahora;
        }
    }

    private sealed class PasarelaSesionIzipayFalsa(bool falla) : IPasarelaSesionIzipay
    {
        public int Llamadas { get; private set; }

        public bool Disponible()
        {
            return true;
        }

        public DatosPublicosIzipay DatosPublicos()
        {
            return new DatosPublicosIzipay("4001061", null, null);
        }

        public Task<string> GenerarAsync(string transaccion, string orden, decimal importe, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            return falla ? throw new HttpRequestException("Respuesta de prueba perdida.") : Task.FromResult(new string('T', 255));
        }
    }

    private sealed class PasarelaFalsa : IPasarelaOrdenes, IPasarelaEventos
    {
        public int Llamadas { get; private set; }
        public bool Falla { get; init; }
        public bool FallaDespuesCrear { get; init; }
        public bool ImporteIncorrecto { get; init; }
        public string EstadoConsulta { get; set; } = "paid";
        public string Referencia { get; init; } = "ord_test_123";
        public bool AlterarImporteAlConsultar { get; init; }
        public OrdenPasarela OrdenCreada { get; private set; }
        public string TipoEvento { get; init; } = "order.status.changed";

        public Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new EventoPasarela(id, TipoEvento, OrdenCreada.Id));
        }

        public bool Disponible()
        {
            return true;
        }

        public string ClavePublica()
        {
            return "pk_test_ficticia";
        }

        public Task<OrdenPasarela> CrearAsync(SolicitudOrdenPasarela solicitud, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            if (Falla)
            {
                throw new HttpRequestException("Respuesta no recibida");
            }

            var centimos = (long)(solicitud.Importe * 100) + (ImporteIncorrecto ? 1 : 0);

            OrdenCreada = new OrdenPasarela(Referencia, centimos, "PEN", solicitud.OrdenId.ToString("N"), "pending");

            if (FallaDespuesCrear)
            {
                throw new HttpRequestException("Respuesta no recibida después de crear la orden.");
            }

            return Task.FromResult(OrdenCreada);
        }

        public Task<OrdenPasarela> ConsultarAsync(string referencia, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(OrdenCreada with { Estado = EstadoConsulta, Centimos = OrdenCreada.Centimos + (AlterarImporteAlConsultar ? 1 : 0) });
        }
    }

    private static SolicitudCheckout Confirmar(OrdenContratacionDetalle orden)
    {
        return new SolicitudCheckout("+51999999999", true, new CondicionesCheckout(orden.CodigoPlan, orden.Ciclo, orden.Importe, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi));
    }

    private static AppDbContext CrearContexto()
    {
        var empresa = new EmpresaActual();
        empresa.Establecer(1);
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        return new AppDbContext(opciones, empresa);
    }

    private static Guid PrepararDatos(AppDbContext db)
    {
        db.Set<DestinoTransferencia>().Add(new DestinoTransferencia { IdPublico = DestinoPrueba, EntidadFinanciera = new EntidadFinanciera { Codigo = "BANCO-DESTINO", Nombre = "Banco de prueba" }, Entidad = "Banco de prueba", Titular = "Titular de prueba", Moneda = "PEN", NumeroCuenta = "123456789" });
        var usuario = new Usuario { Id = 1, Correo = "dueno@example.invalid", Nombres = "Usuario", ApellidoPaterno = "Prueba", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio" };
        var cuenta = new Cuenta { Id = 1, Nombre = "Cuenta", CorreoContacto = "dueno@example.invalid" };
        var prueba = new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", Descripcion = "Plan de prueba" };
        var basico = new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", Descripcion = "Plan", PrecioMensual = 39, PrecioAnual = 390 };
        db.Usuarios.Add(usuario);
        db.Cuentas.Add(cuenta);
        db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, CuentaId = 1, Usuario = usuario, UsuarioId = 1, EsPropietario = true });
        db.Empresas.Add(new Empresa { Id = 1, Cuenta = cuenta, CuentaId = 1, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Av. Prueba 123", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" });
        db.Planes.AddRange(prueba, basico);
        db.Suscripciones.Add(new Suscripcion { Cuenta = cuenta, CuentaId = 1, Plan = prueba, PlanId = 1, Estado = EstadoSuscripcion.Prueba, FechaInicio = DateTime.UtcNow, FinPrueba = DateTime.UtcNow.AddDays(30) });

        return usuario.IdPublico;
    }

    private static CotizacionPlanesService CrearServicio(AppDbContext db)
    {
        return new CotizacionPlanesService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System);
    }

    private static OrdenesContratacionService CrearServicioOrdenes(AppDbContext db)
    {
        return new OrdenesContratacionService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), new OrdenesContratacionRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), new CotizacionCambioService(new EmpresasRepository(db), new SeguridadRepository(db), new SuscripcionesRepository(db), TimeProvider.System, new CuponesRepository(db)), new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }

    private static CheckoutService CrearCheckout(AppDbContext db, IPasarelaOrdenes pasarela)
    {
        return new CheckoutService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }

    private static CargosTokenizadosService CrearCargos(AppDbContext db, IPasarelaCargos pasarela)
    {
        return new CargosTokenizadosService(new EmpresasRepository(db), new SeguridadRepository(db), new UsuariosRepository(db), new IntentosPagoRepository(db), new PagosVerificadosRepository(db), new AplicacionPagosRepository(db), new CuponesRepository(db), CrearServicio(db), CrearServicioOrdenes(db), pasarela, new OpcionesCheckout { MinutosVigencia = 60 }, TimeProvider.System);
    }
}