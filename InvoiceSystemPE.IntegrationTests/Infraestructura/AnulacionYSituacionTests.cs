using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Anulación de comprobantes (sin duplicar solicitudes) y situación que se muestra en el listado y el detalle.
/// </summary>
[TestFixture]
public class AnulacionYSituacionTests
{
    /// <summary>Con una anulación en proceso no se puede pedir otra; si SUNAT la rechaza, sí.</summary>
    [Test]
    public async Task No_se_puede_pedir_dos_veces_la_anulacion_mientras_esta_en_proceso()
    {
        await using var db = Contexto();
        var factura = await AgregarAsync(db, new Comprobante { Id = 1, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 3, Estado = EstadoComprobante.Aceptado, FechaEmision = HoraPeru.Ahora(TimeProvider.System) });
        var servicio = Servicio(db);

        var primera = await servicio.AnularAsync(factura.IdPublico, new SolicitudAnulacion("ERROR EN LA EMISION"));
        var segunda = await servicio.AnularAsync(factura.IdPublico, new SolicitudAnulacion("ERROR EN LA EMISION"));
        (await db.ComunicacionesBaja.SingleAsync()).Estado = EstadoEnvioLote.Rechazado;
        await db.SaveChangesAsync();
        var tercera = await servicio.AnularAsync(factura.IdPublico, new SolicitudAnulacion("ERROR EN LA EMISION"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.Status, Is.True);
            Assert.That(segunda.Status, Is.False, "Ya hay una baja sin respuesta de SUNAT.");
            Assert.That(tercera.Status, Is.True, "Tras un rechazo se puede volver a pedir.");
            Assert.That(await db.ComunicacionesBaja.CountAsync(), Is.EqualTo(2));
        }
    }

    /// <summary>No se da de baja pasado el plazo de 7 días, con notas vigentes ni si una nota de crédito ya lo anuló.</summary>
    [Test]
    public async Task La_baja_respeta_plazo_notas_vigentes_y_nota_de_credito_total()
    {
        await using var db = Contexto();
        var hoy = HoraPeru.Ahora(TimeProvider.System);
        var vencida = await AgregarAsync(db, new Comprobante { Id = 1, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 1, Estado = EstadoComprobante.Aceptado, FechaEmision = hoy.AddDays(-8) });
        var conNota = await AgregarAsync(db, new Comprobante { Id = 2, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 2, Estado = EstadoComprobante.Aceptado, FechaEmision = hoy, Total = 100 });
        await AgregarAsync(db, new Comprobante { Id = 3, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "07", Serie = "FC01", Numero = 1, Estado = EstadoComprobante.Aceptado, FechaEmision = hoy, DocumentoModificadoId = 2, MotivoCodigo = "04", Total = 30 });
        var anuladaConNota = await AgregarAsync(db, new Comprobante { Id = 4, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 3, Estado = EstadoComprobante.Aceptado, FechaEmision = hoy, Total = 50 });
        await AgregarAsync(db, new Comprobante { Id = 5, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "07", Serie = "FC01", Numero = 2, Estado = EstadoComprobante.Aceptado, FechaEmision = hoy, DocumentoModificadoId = 4, MotivoCodigo = "01", Total = 50 });
        var servicio = Servicio(db);

        var resultadoVencida = await servicio.AnularAsync(vencida.IdPublico, new SolicitudAnulacion("ERROR"));
        var resultadoConNota = await servicio.AnularAsync(conNota.IdPublico, new SolicitudAnulacion("ERROR"));
        var resultadoAnulada = await servicio.AnularAsync(anuladaConNota.IdPublico, new SolicitudAnulacion("ERROR"));
        var situacion = await new ComprobantesRepository(db).ObtenerSituacionAsync([conNota.Id, anuladaConNota.Id]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultadoVencida.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict180));
            Assert.That(resultadoConNota.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict181));
            Assert.That(resultadoAnulada.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict182));
            Assert.That(await db.ComunicacionesBaja.CountAsync(), Is.Zero);
            Assert.That(situacion[conNota.Id].TotalNotasCredito, Is.EqualTo(30));
            Assert.That(situacion[conNota.Id].AnuladoConNota, Is.Null, "Un descuento global no anula la factura.");
            Assert.That(situacion[anuladaConNota.Id].AnuladoConNota, Is.EqualTo("FC01-00000002"));
        }
    }

    /// <summary>La situación junta la última anulación y las notas vigentes de cada comprobante.</summary>
    [Test]
    public async Task Situacion_indica_anulacion_y_notas_vigentes()
    {
        await using var db = Contexto();
        var factura = await AgregarAsync(db, new Comprobante { Id = 1, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 1, Estado = EstadoComprobante.Aceptado });
        var boleta = await AgregarAsync(db, new Comprobante { Id = 2, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "03", Serie = "B001", Numero = 1, Estado = EstadoComprobante.Aceptado });
        await AgregarAsync(db, new Comprobante { Id = 3, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "07", Serie = "FC01", Numero = 1, Estado = EstadoComprobante.Aceptado, DocumentoModificadoId = 1 });
        await AgregarAsync(db, new Comprobante { Id = 4, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "08", Serie = "FD01", Numero = 1, Estado = EstadoComprobante.Rechazado, DocumentoModificadoId = 1 });
        var rechazado = new ResumenDiario { Id = 1, EmpresaId = 1, Identificador = "RC-20261226-1", Estado = EstadoEnvioLote.Rechazado, SunatMensaje = "Rechazado" };
        rechazado.Detalles.Add(new ResumenDiarioDetalle { EmpresaId = 1, ComprobanteId = boleta.Id, Condicion = CondicionResumen.Anular });
        var enviado = new ResumenDiario { Id = 2, EmpresaId = 1, Identificador = "RC-20261226-2", Estado = EstadoEnvioLote.Enviado };
        enviado.Detalles.Add(new ResumenDiarioDetalle { EmpresaId = 1, ComprobanteId = boleta.Id, Condicion = CondicionResumen.Anular });
        db.ResumenesDiarios.AddRange(rechazado, enviado);
        await db.SaveChangesAsync();

        var situacion = await new ComprobantesRepository(db).ObtenerSituacionAsync([factura.Id, boleta.Id]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(situacion[factura.Id].NotasCredito, Is.EqualTo(1));
            Assert.That(situacion[factura.Id].NotasDebito, Is.Zero, "Una nota rechazada no cuenta.");
            Assert.That(situacion[factura.Id].EstadoAnulacion, Is.Null);
            Assert.That(situacion[boleta.Id].EstadoAnulacion, Is.EqualTo(EstadoEnvioLote.Enviado), "Manda el lote más reciente.");
            Assert.That(situacion[boleta.Id].LoteAnulacion, Is.EqualTo("RC-20261226-2"));
        }
    }

    /// <summary>Buscar "F001-1" encuentra la factura y sus notas; buscar la nota encuentra la factura. El filtro de situación también.</summary>
    [Test]
    public async Task Busqueda_por_numero_encuentra_los_documentos_relacionados()
    {
        await using var db = Contexto();
        var factura = await AgregarAsync(db, new Comprobante { Id = 1, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 1, Estado = EstadoComprobante.Aceptado });
        await AgregarAsync(db, new Comprobante { Id = 2, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "07", Serie = "FC01", Numero = 1, Estado = EstadoComprobante.Aceptado, DocumentoModificadoId = 1, DocModificadoTipo = "01", DocModificadoSerie = "F001", DocModificadoNumero = 1 });
        await AgregarAsync(db, new Comprobante { Id = 3, EmpresaId = 1, IdPublico = Guid.NewGuid(), TipoDocumento = "01", Serie = "F001", Numero = 2, Estado = EstadoComprobante.Aceptado });
        var repositorio = new ComprobantesRepository(db);

        var (Items, _) = await repositorio.BuscarAsync(new FiltroComprobantes("07", Texto: "F001-1"), 1, 20);
        var facturaDeLaNota = await repositorio.BuscarAsync(new FiltroComprobantes("01", Texto: "FC01-1"), 1, 20);
        var conNotaCredito = await repositorio.BuscarAsync(new FiltroComprobantes("01", Situacion: SituacionComprobanteFiltro.ConNotaCredito), 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Items.Select(c => c.Serie), Is.EqualTo(["FC01"]));
            Assert.That(facturaDeLaNota.Items.Select(c => c.Id), Is.EqualTo([factura.Id]));
            Assert.That(conNotaCredito.Items.Select(c => c.Id), Is.EqualTo([factura.Id]));
        }
    }

    /// <summary>Servicio de lotes sobre el contexto de prueba.</summary>
    /// <param name="db">Contexto.</param>
    /// <returns>El servicio.</returns>
    private static LotesSunatService Servicio(AppDbContext db)
    {
        return new LotesSunatService(new LotesSunatRepository(db), new ComprobantesRepository(db),
            new RegistroAuditoriaRepository(db, new ClienteSinSolicitud(), TimeProvider.System), TimeProvider.System);
    }

    /// <summary>Contexto en memoria con la empresa 1 activa.</summary>
    /// <returns>El contexto.</returns>
    private static AppDbContext Contexto()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, empresaActual);
    }

    /// <summary>Guarda un comprobante.</summary>
    /// <param name="db">Contexto.</param>
    /// <param name="comprobante">Comprobante.</param>
    /// <returns>El comprobante guardado.</returns>
    private static async Task<Comprobante> AgregarAsync(AppDbContext db, Comprobante comprobante)
    {
        comprobante.ClienteTipoDocumento = "6";
        comprobante.ClienteNumeroDocumento = "20100000009";
        comprobante.ClienteNombre = "COMERCIAL DE PRUEBA DOS S.A.C.";
        comprobante.MontoEnLetras = "CIEN CON 00/100 SOLES";
        db.Comprobantes.Add(comprobante);
        await db.SaveChangesAsync();
        return comprobante;
    }
}