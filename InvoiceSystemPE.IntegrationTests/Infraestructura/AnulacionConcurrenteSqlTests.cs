using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Pedidos de baja simultáneos con SQL Server LocalDB: el bloqueo de la cuenta hace que el segundo espere al primero y
/// no se creen dos comunicaciones de baja para el mismo comprobante (doble clic, reintento o dos usuarios a la vez).
/// </summary>
[TestFixture]
public sealed class AnulacionConcurrenteSqlTests
{
    /// <summary>Dos pedidos de baja a la vez del mismo comprobante crean una sola comunicación de baja.</summary>
    /// <returns>Tarea de la prueba.</returns>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Dos_pedidos_de_baja_simultaneos_crean_un_solo_lote_en_sql()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, Empresa(null));
        try
        {
            await db.Database.MigrateAsync();
            var cuenta = new Cuenta { Nombre = "Cuenta", CorreoContacto = "titular@example.invalid", Activo = true };
            var empresa = new Empresa { Cuenta = cuenta, Ruc = "20131312955", RazonSocial = "Empresa", Direccion = "Dirección", Departamento = "Lima", Provincia = "Lima", Distrito = "Lima", Ubigeo = "150101" };
            db.Empresas.Add(empresa);
            await db.SaveChangesAsync();
            var factura = new Comprobante
            {
                EmpresaId = empresa.Id,
                TipoDocumento = TipoDocumento.Factura,
                Serie = "F001",
                Numero = 1,
                Estado = EstadoComprobante.Aceptado,
                FechaEmision = HoraPeru.Ahora(TimeProvider.System),
                ClienteTipoDocumento = "6",
                ClienteNumeroDocumento = "20100070970",
                ClienteNombre = "Cliente",
                MontoEnLetras = "CIENTO DIECIOCHO CON 00/100 SOLES",
                Total = 118m
            };
            db.Comprobantes.Add(factura);
            await db.SaveChangesAsync();

            await using var primero = new AppDbContext(opciones, Empresa(empresa.Id));
            await using var segundo = new AppDbContext(opciones, Empresa(empresa.Id));
            var resultados = await Task.WhenAll(
                Servicio(primero).AnularAsync(factura.IdPublico, new SolicitudAnulacion("ERROR EN LA EMISION")),
                Servicio(segundo).AnularAsync(factura.IdPublico, new SolicitudAnulacion("ERROR EN LA EMISION")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultados.Count(r => r.Status), Is.EqualTo(1), "Solo un pedido de baja procede.");
                Assert.That(resultados.Single(r => !r.Status).MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict179));
                Assert.That(await db.ComunicacionesBaja.IgnoreQueryFilters().CountAsync(), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Servicio de lotes sobre su propio contexto (cada pedido llega en su propia solicitud).</summary>
    /// <param name="db">Contexto del pedido.</param>
    /// <returns>El servicio.</returns>
    private static LotesSunatService Servicio(AppDbContext db)
    {
        return new LotesSunatService(new LotesSunatRepository(db), new ComprobantesRepository(db),
            new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
    }

    /// <summary>Empresa activa del contexto; sin empresa, el contexto se usa solo para preparar y limpiar la base.</summary>
    /// <param name="empresaId">Empresa activa o <c>null</c>.</param>
    /// <returns>La empresa activa.</returns>
    private static EmpresaActual Empresa(int? empresaId)
    {
        var empresaActual = new EmpresaActual();
        if (empresaId is null)
        {
            empresaActual.QuitarFiltro();
        }
        else
        {
            empresaActual.Establecer(empresaId.Value);
        }

        return empresaActual;
    }
}