using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Recorrido completo con la API en memoria: registrar una empresa, editarla, registrar clientes, crear un
/// perfil, dar acceso a otra persona con contraseña temporal y comprobar que sus permisos se respetan.
/// </summary>
[TestFixture]
public class EmpresasYSeguridadTests
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Clave = "Factura2027";

    /// <summary>
    /// Almacena el estado asociado a _factory.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory;
    /// <summary>
    /// Campos obligatorios al registrar una empresa.
    /// </summary>
    private static readonly string[] CamposObligatoriosEmpresa = ["ruc", "razonSocial", "direccion", "ubigeo"];

    /// <summary>
    /// Permisos del perfil de prueba "Caja".
    /// </summary>
    private static readonly string[] PermisosCaja = ["clientes.ver"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        var baseDatos = $"empresas-{Guid.NewGuid()}";
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
            });
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Planes.Add(new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", Descripcion = "Plan de pruebas.", MaxEmpresas = 1, MaxUsuarios = 2, MaxComprobantesMes = 50, PermiteApi = true });
        db.Ubigeos.Add(new Ubigeo { Codigo = "150122", Departamento = "LIMA", Provincia = "LIMA", Distrito = "MIRAFLORES" });
        db.SaveChanges();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    /// <summary>Una persona invitada sin cuenta propia recibe la prueba configurada al crearla.</summary>
    [Test]
    public async Task Usuario_invitado_crea_cuenta_propia_con_prueba()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var usuario = new Usuario { Correo = "invitado-cuenta@ejemplo.pe", Nombres = "Persona", ApellidoPaterno = "Invitada", ApellidoMaterno = "Prueba", PasswordHash = "hash-ficticio", Activo = true };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        var servicio = scope.ServiceProvider.GetRequiredService<IEmpresasService>();

        var resultado = await servicio.RegistrarAsync(usuario.IdPublico, new DatosEmpresa("20131312955", "Empresa propia", null, "Av. Prueba 123", null, "150122", null, null));

        Assert.That(resultado.Status, Is.True, resultado.Message);
        var cuenta = await db.Cuentas.Include(x => x.Suscripciones).SingleAsync(x => x.Usuarios.Any(u => u.UsuarioId == usuario.Id && u.EsPropietario));
        var prueba = cuenta.Suscripciones.Single();
        var empresa = await db.Empresas.IgnoreQueryFilters().SingleAsync(x => x.IdPublico == resultado.Value.IdPublico);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(prueba.Estado, Is.EqualTo(EstadoSuscripcion.Prueba));
            Assert.That(prueba.FinPrueba.Value - prueba.FechaInicio, Is.EqualTo(TimeSpan.FromDays(30)));
            Assert.That(prueba.LimitePruebaComprobantes, Is.EqualTo(50));
            Assert.That((await scope.ServiceProvider.GetRequiredService<ISuscripcionesService>().PuedeUsarApiAsync(empresa.Id)).Status, Is.False);
        }
    }

    /// <summary>
    /// Cliente HTTP con su propio almacén de cookies (un navegador por persona).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private HttpClient Navegador()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static async Task<JsonElement> Json(HttpResponseMessage respuesta)
    {
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        return contenido.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && contenido.TryGetProperty("value", out var valor)
            ? valor
            : contenido;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static JsonElement Errores(JsonElement respuesta)
    {
        return respuesta.TryGetProperty("metadata", out var metadata)
        ? metadata
        : respuesta.GetProperty("errors");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    private static void ConToken(HttpClient cliente, JsonElement sesion)
    {
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
    }

    /// <summary>
    /// Inicia sesión con una cuenta que ya fue creada.
    /// </summary>
    /// <param name="cliente">Navegador que iniciará sesión.</param>
    /// <param name="correo">Correo de la cuenta.</param>
    /// <returns>La sesión iniciada.</returns>
    private static async Task<JsonElement> IniciarSesion(HttpClient cliente, string correo)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo,
            clave = Clave
        });

        return await Json(respuesta);
    }

    /// <summary>El token pierde los permisos revocados y el acceso al desactivar la empresa.</summary>
    [Test]
    public async Task Empresa_desactivada_no_permite_usar_el_token_anterior()
    {
        using var cliente = Navegador();
        var registroUsuario = await cliente.PostAsJsonAsync("/api/auth/registro", new { nombres = "Ana", apellidoPaterno = "Torres", apellidoMaterno = "Prado", correo = "desactivacion@ejemplo.pe", clave = Clave });
        Assert.That(registroUsuario.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        ConToken(cliente, await IniciarSesion(cliente, "desactivacion@ejemplo.pe"));
        var registro = await cliente.PostAsJsonAsync("/api/empresas", new { ruc = "20131312955", razonSocial = "Empresa de prueba", direccion = "Av. Prueba 123", ubigeo = "150122" });
        Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var empresaId = (await Json(registro)).GetProperty("idPublico").GetGuid();
        ConToken(cliente, await Json(await cliente.PostAsJsonAsync("/api/auth/empresa", new { idPublico = empresaId })));
        Assert.That((await cliente.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var empresa = await db.Empresas.SingleAsync(x => x.IdPublico == empresaId);
            var acceso = await db.EmpresasUsuarios.IgnoreQueryFilters().Include(x => x.Perfil).ThenInclude(x => x.Permisos).SingleAsync(x => x.EmpresaId == empresa.Id);
            acceso.Perfil.EsAdministrador = false;
            db.RemoveRange(acceso.Perfil.Permisos);
            await db.SaveChangesAsync();
        }

        Assert.That((await cliente.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var empresa = await db.Empresas.SingleAsync(x => x.IdPublico == empresaId);
            empresa.Activo = false;
            await db.SaveChangesAsync();
        }

        Assert.That((await cliente.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var empresa = await db.Empresas.Include(x => x.Cuenta).SingleAsync(x => x.IdPublico == empresaId);
            empresa.Activo = true;
            empresa.Cuenta.Activo = false;
            var acceso = await db.EmpresasUsuarios.IgnoreQueryFilters().Include(x => x.Perfil).SingleAsync(x => x.EmpresaId == empresa.Id);
            acceso.Perfil.EsAdministrador = true;
            await db.SaveChangesAsync();
        }

        Assert.That((await cliente.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Empresa_clientes_perfiles_y_usuarios()
    {
        // 1. La dueña se registra y registra su empresa.
        using var duena = Navegador();
        await duena.PostAsJsonAsync("/api/auth/registro",
            new
            {
                nombres = "Rosa",
                apellidoPaterno = "Torres",
                apellidoMaterno = "Prado",
                correo = "rosa@ejemplo.pe",
                clave = Clave
            });
        var sesion = await IniciarSesion(duena, "rosa@ejemplo.pe");
        ConToken(duena, sesion);

        var sinEmpresa = await duena.GetAsync("/api/clientes");
        Assert.That(sinEmpresa.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "Sin empresa activa no hay clientes.");

        var invalida = await duena.PostAsJsonAsync("/api/empresas", new
        {
            ruc = "20131312956",
            razonSocial = "",
            direccion = "",
            ubigeo = "999999"
        });
        Assert.That(invalida.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var respuestaInvalida = await Json(invalida);
        var errores = Errores(respuestaInvalida);
        var codigos = respuestaInvalida.GetProperty("messageCodes");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CamposObligatoriosEmpresa.All(c => errores.TryGetProperty(c, out _)), Is.True);
            Assert.That(codigos.GetProperty("ruc")[0].GetString(), Is.EqualTo("CompanyValidation.InvalidRucChecksum"));
            Assert.That(codigos.GetProperty("razonSocial")[0].GetString(), Is.EqualTo("CompanyAndVoucher.RequiredLegalName"));
            Assert.That(codigos.GetProperty("direccion")[0].GetString(), Is.EqualTo("CompanyAndVoucher.RequiredAddress"));
        }

        var registro = await duena.PostAsJsonAsync("/api/empresas", new
        {
            ruc = "20131312955",
            razonSocial = "  Pollería   El Buen Sabor S.A.C. ",
            direccion = "Av. Larco 123",
            ubigeo = "150122"
        });
        var envoltorio = await registro.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(registro.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(envoltorio.GetProperty("message").GetString(), Is.EqualTo("Empresa registrada correctamente."));
            Assert.That(envoltorio.GetProperty("messageCode").GetString(), Is.EqualTo("Operations.CompanyCreated"));
        }

        var empresa = envoltorio.GetProperty("value");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(empresa.GetProperty("razonSocial").GetString(), Is.EqualTo("Pollería El Buen Sabor S.A.C."));
            Assert.That(empresa.GetProperty("distrito").GetString(), Is.EqualTo("MIRAFLORES"));
        }

        var duplicada = await duena.PostAsJsonAsync("/api/empresas", new
        {
            ruc = "20131312955",
            razonSocial = "Otra",
            direccion = "X",
            ubigeo = "150122"
        });
        var errorDuplicado = await duplicada.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(duplicada.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(errorDuplicado.GetProperty("errorCode").GetString(), Is.EqualTo("409"));
            Assert.That(errorDuplicado.GetProperty("messageCode").GetString(), Is.EqualTo("BusinessErrors.Conflict016"));
        }

        // 2. Pasa a trabajar con la empresa: el token trae su perfil y todos los permisos.
        sesion = await Json(await duena.PostAsJsonAsync("/api/auth/empresa", new
        {
            idPublico = empresa.GetProperty("idPublico").GetGuid()
        }));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sesion.GetProperty("empresa").GetProperty("perfil").GetString(), Is.EqualTo("Administrador"));
            Assert.That(sesion.GetProperty("empresa").GetProperty("permisos").EnumerateArray().Select(p => p.GetString()), Does.Contain("seguridad.administrar"));
        }
        ConToken(duena, sesion);

        using (var documentoInvalido = await duena.GetAsync("/api/clientes/consultar?tipoDocumento=9&numero=123"))
        {
            var detalleDocumento = await Json(documentoInvalido);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(documentoInvalido.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(detalleDocumento.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
                Assert.That(detalleDocumento.GetProperty("messageCodes").GetProperty("tipoDocumento")[0].GetString(), Is.EqualTo("Customer.ChooseDocumentType"));
            }
        }
        using (var anonimo = Navegador())
        {
            Assert.That((await anonimo.GetAsync("/api/configuracion/plan/medios-pago")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        using (var medios = await duena.GetAsync("/api/configuracion/plan/medios-pago"))
        {
            Assert.That(medios.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var configuracion = await Json(medios);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(configuracion.GetProperty("checkoutPruebaConfigurado").GetBoolean(), Is.False);
                Assert.That(configuracion.GetProperty("cargoPruebaConfigurado").GetBoolean(), Is.False);
                Assert.That(configuracion.GetProperty("transferenciaConfigurada").GetBoolean(), Is.False);
            }
        }

        using (var transferencia = await duena.GetAsync("/api/configuracion/plan/transferencia"))
        {
            Assert.That(transferencia.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var datosTransferencia = await Json(transferencia);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(datosTransferencia.GetProperty("configurada").GetBoolean(), Is.False);
                Assert.That(datosTransferencia.GetProperty("cuentas").GetArrayLength(), Is.Zero);
            }
        }

        var editada = await duena.PutAsJsonAsync("/api/empresas/actual", new
        {
            razonSocial = "Pollería El Buen Sabor S.A.C.",
            nombreComercial = "El Buen Sabor",
            direccion = "Av. Larco 456",
            ubigeo = "150122",
            correo = "Ventas@BuenSabor.pe"
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(editada.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(editada)).GetProperty("correo").GetString(), Is.EqualTo("ventas@buensabor.pe"));
        }

        // 3. Clientes.
        var cliente = await duena.PostAsJsonAsync("/api/clientes", new
        {
            tipoDocumento = "6",
            numeroDocumento = "20131312955",
            nombre = "Cliente Uno S.A.C."
        });
        var respuestaCliente = await cliente.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cliente.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(respuestaCliente.GetProperty("message").GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseMessages.Operations.CustomerCreated));
            Assert.That(respuestaCliente.GetProperty("messageCode").GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseCodes.Messages.Operations.CustomerCreated));
        }
        var repetido = await duena.PostAsJsonAsync("/api/clientes", new
        {
            tipoDocumento = "6",
            numeroDocumento = "20131312955",
            nombre = "Otro"
        });
        Assert.That(repetido.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var dniMalo = await duena.PostAsJsonAsync("/api/clientes", new
        {
            tipoDocumento = "1",
            numeroDocumento = "123",
            nombre = "Juan"
        });
        var dniInvalido = await Json(dniMalo);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errores(dniInvalido).GetProperty("numeroDocumento")[0].GetString(), Is.EqualTo("El DNI debe tener 8 dígitos."));
            Assert.That(dniInvalido.GetProperty("messageCodes").GetProperty("numeroDocumento")[0].GetString(), Is.EqualTo("CustomerValidation.DniLength"));
        }
        await duena.PostAsJsonAsync("/api/clientes", new
        {
            tipoDocumento = "1",
            numeroDocumento = "45678901",
            nombre = "Ana Quispe"
        });
        var lista = await Json(await duena.GetAsync("/api/clientes"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(lista.GetProperty("total").GetInt32(), Is.EqualTo(2));
            Assert.That(lista.GetProperty("items")[0].GetProperty("nombre").GetString(), Is.EqualTo("Ana Quispe"));
        }

        // 4. Perfiles: los tres predefinidos y uno nuevo. Crear perfiles y dar accesos es crítico: pide volver a
        // confirmar la contraseña (403 reautenticacion-requerida) y luego funciona con el token nuevo.
        var perfiles = await Json(await duena.GetAsync("/api/seguridad/perfiles"));
        var sinConfirmar = await duena.PostAsJsonAsync("/api/seguridad/perfiles", new { nombre = "Caja", permisos = PermisosCaja });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinConfirmar.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            var respuestaReautenticacion = await Json(sinConfirmar);
            Assert.That(respuestaReautenticacion.GetProperty("errorCode").GetString(), Is.EqualTo("reautenticacion-requerida"));
            Assert.That(respuestaReautenticacion.GetProperty("metadata").GetProperty("requiereCodigo").GetBoolean(), Is.False);
        }
        var claveMala = await duena.PostAsJsonAsync("/api/perfil/seguridad/reautenticar", new { clave = "otra" });
        var detalleClaveMala = await Json(claveMala);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(claveMala.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Una contraseña errada no cierra la sesión (no es 401).");
            Assert.That(detalleClaveMala.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
            Assert.That(detalleClaveMala.GetProperty("messageCodes").GetProperty("clave")[0].GetString(), Is.EqualTo("ControllerValidation.Message004"));
        }
        ConToken(duena, await Json(await duena.PostAsJsonAsync("/api/perfil/seguridad/reautenticar", new { clave = Clave })));
        Assert.That(perfiles.EnumerateArray().Select(p => p.GetProperty("nombre").GetString()), Is.EquivalentTo(["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"]));
        var caja = await duena.PostAsJsonAsync("/api/seguridad/perfiles", new
        {
            nombre = "Caja",
            permisos = PermisosCaja
        });
        Assert.That(caja.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var idCaja = (await Json(caja)).GetProperty("idPublico").GetGuid();
        var admin = perfiles[0].GetProperty("idPublico").GetGuid();
        Assert.That((await duena.PutAsJsonAsync($"/api/seguridad/perfiles/{admin}", new
        {
            nombre = "Jefe",
            permisos = PermisosCaja
        })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden), "El perfil Administrador no se modifica.");

        // 5. Da acceso a una persona sin cuenta: se crea con contraseña temporal.
        var agregado = await duena.PostAsJsonAsync("/api/seguridad/usuarios", new
        {
            correo = "luis@ejemplo.pe",
            nombres = "Luis",
            apellidoPaterno = "Ramos",
            apellidoMaterno = "Prado",
            perfilIdPublico = idCaja
        });
        Assert.That(agregado.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var nuevo = await Json(agregado);
        var claveTemporal = nuevo.GetProperty("claveTemporal").GetString();
        var luisId = nuevo.GetProperty("usuario").GetProperty("idPublico").GetGuid();

        var yoMismo = (await Json(await duena.GetAsync("/api/seguridad/usuarios"))).EnumerateArray().Single(u => u.GetProperty("esUstedMismo").GetBoolean());
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await duena.DeleteAsync($"/api/seguridad/usuarios/{yoMismo.GetProperty("idPublico").GetGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await duena.DeleteAsync($"/api/seguridad/perfiles/{idCaja}")).StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "El perfil está en uso.");
        }

        // 6. Luis entra con la temporal: solo puede cambiarla.
        using var luis = Navegador();
        var sesionLuis = await Json(await luis.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "luis@ejemplo.pe",
            clave = claveTemporal
        }));
        Assert.That(sesionLuis.GetProperty("usuario").GetProperty("debeCambiarClave").GetBoolean(), Is.True);
        ConToken(luis, sesionLuis);
        Assert.That((await luis.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        var cambio = await luis.PostAsJsonAsync("/api/auth/cambiar-clave", new
        {
            claveActual = claveTemporal,
            claveNueva = "Luis2027Caja"
        });
        Assert.That(cambio.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        sesionLuis = await Json(await luis.PostAsync("/api/auth/renovar", null));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sesionLuis.GetProperty("usuario").GetProperty("debeCambiarClave").GetBoolean(), Is.False);
            Assert.That(sesionLuis.GetProperty("empresa").GetProperty("perfil").GetString(), Is.EqualTo("Caja"));
        }
        ConToken(luis, sesionLuis);

        using (Assert.EnterMultipleScope())
        {
            // 7. Con el perfil Caja ve clientes, pero no los edita ni administra la seguridad.
            Assert.That((await luis.GetAsync("/api/clientes")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await luis.PostAsJsonAsync("/api/clientes", new
            {
                tipoDocumento = "1",
                numeroDocumento = "11111111",
                nombre = "X"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await luis.GetAsync("/api/seguridad/usuarios")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        // 8. Mi perfil.
        var perfil = await luis.PutAsJsonAsync("/api/perfil", new
        {
            nombres = "Luis Alberto",
            apellidoPaterno = "Ramos",
            apellidoMaterno = "Prado",
            telefono = "987 654 321"
        });
        Assert.That((await Json(perfil)).GetProperty("telefono").GetString(), Is.EqualTo("987 654 321"));

        // 9. La dueña restablece el acceso de Luis (perdió su contraseña): contraseña temporal nueva y sesiones cerradas.
        var restablecido = await duena.PostAsync($"/api/seguridad/usuarios/{luisId}/restablecer-acceso", null);
        Assert.That(restablecido.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var nuevaTemporal = (await Json(restablecido)).GetProperty("claveTemporal").GetString();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nuevaTemporal, Is.Not.EqualTo(claveTemporal).And.Not.Empty);
            Assert.That((await luis.PostAsync("/api/auth/renovar", null)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "Sus sesiones se cerraron.");
        }
        var yoMismoRestablecer = await duena.PostAsync($"/api/seguridad/usuarios/{yoMismo.GetProperty("idPublico").GetGuid()}/restablecer-acceso", null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(yoMismoRestablecer.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

            // 10. La dueña le quita el acceso (baja lógica): desaparece de la lista y volver a darle acceso lo reactiva.
            Assert.That((await duena.DeleteAsync($"/api/seguridad/usuarios/{luisId}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }
        var trasBaja = (await Json(await duena.GetAsync("/api/seguridad/usuarios"))).EnumerateArray().Select(u => u.GetProperty("idPublico").GetGuid()).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(trasBaja, Does.Not.Contain(luisId));
            Assert.That((await duena.DeleteAsync($"/api/seguridad/perfiles/{idCaja}")).StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                "Un perfil con accesos históricos no se elimina para conservar los vínculos.");
        }
        var reactivado = await duena.PostAsJsonAsync("/api/seguridad/usuarios", new
        {
            correo = "luis@ejemplo.pe",
            perfilIdPublico = admin
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reactivado.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That((await Json(reactivado)).GetProperty("usuario").GetProperty("idPublico").GetGuid(), Is.EqualTo(luisId));
        }
    }
}