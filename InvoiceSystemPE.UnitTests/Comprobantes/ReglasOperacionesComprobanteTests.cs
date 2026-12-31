using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Comprobantes;

/// <summary>Qué se puede hacer con un comprobante emitido: baja dentro del plazo y notas según las que ya tiene.</summary>
[TestFixture]
public sealed class ReglasOperacionesComprobanteTests
{
    /// <summary>Fecha de hoy en las pruebas.</summary>
    private static readonly DateOnly Hoy = new(2026, 12, 27);

    /// <summary>Recién emitida y sin notas: admite baja y notas, con el saldo completo.</summary>
    [Test]
    public void Factura_aceptada_sin_notas_admite_baja_y_notas()
    {
        var acciones = ReglasOperacionesComprobante.Evaluar(Factura(Hoy), null, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(acciones.PuedeAnular, Is.True);
            Assert.That(acciones.AnularHasta, Is.EqualTo(new DateOnly(2027, 1, 3)));
            Assert.That(acciones.PuedeEmitirNotaCredito, Is.True);
            Assert.That(acciones.PuedeEmitirNotaDebito, Is.True);
            Assert.That(acciones.SaldoNotaCredito, Is.EqualTo(100));
        }
    }

    /// <summary>El séptimo día todavía se puede; el octavo, no (se anula con nota de crédito).</summary>
    [Test]
    public void La_baja_vence_a_los_7_dias_calendario()
    {
        var septimo = ReglasOperacionesComprobante.Evaluar(Factura(Hoy.AddDays(-7)), null, Hoy);
        var octavo = ReglasOperacionesComprobante.Evaluar(Factura(Hoy.AddDays(-8)), null, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(septimo.PuedeAnular, Is.True);
            Assert.That(octavo.PuedeAnular, Is.False);
            Assert.That(octavo.MotivoNoAnular, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict180));
            Assert.That(octavo.PuedeEmitirNotaCredito, Is.True, "Vencida la baja, se anula con nota de crédito.");
        }
    }

    /// <summary>Con una nota de crédito parcial: no hay baja y el saldo baja; una nota de débito sigue permitida.</summary>
    [Test]
    public void Con_nota_de_credito_parcial_no_hay_baja_y_queda_el_saldo()
    {
        var datos = new SituacionComprobanteDatos(1, null, null, null, 1, 0) { TotalNotasCredito = 30 };

        var acciones = ReglasOperacionesComprobante.Evaluar(Factura(Hoy), datos, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(acciones.PuedeAnular, Is.False);
            Assert.That(acciones.MotivoNoAnular, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict181));
            Assert.That(acciones.SaldoNotaCredito, Is.EqualTo(70));
            Assert.That(acciones.PuedeEmitirNotaCredito, Is.True);
            Assert.That(acciones.PuedeEmitirNotaDebito, Is.True);
        }
    }

    /// <summary>Si las notas de crédito ya cubren el total, no hay saldo para otra.</summary>
    [Test]
    public void Sin_saldo_no_admite_otra_nota_de_credito()
    {
        var datos = new SituacionComprobanteDatos(1, null, null, null, 2, 0) { TotalNotasCredito = 100 };

        var acciones = ReglasOperacionesComprobante.Evaluar(Factura(Hoy), datos, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(acciones.PuedeEmitirNotaCredito, Is.False);
            Assert.That(acciones.SaldoNotaCredito, Is.Zero);
        }
    }

    /// <summary>Anulada con una nota de crédito total: ni baja ni más notas.</summary>
    [Test]
    public void Anulada_con_nota_de_credito_total_no_admite_nada()
    {
        var datos = new SituacionComprobanteDatos(1, null, null, null, 1, 0) { TotalNotasCredito = 100, AnuladoConNota = "FC01-00000001" };

        var acciones = ReglasOperacionesComprobante.Evaluar(Factura(Hoy), datos, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(acciones.PuedeAnular, Is.False);
            Assert.That(acciones.PuedeEmitirNotaCredito, Is.False);
            Assert.That(acciones.PuedeEmitirNotaDebito, Is.False);
            Assert.That(acciones.MotivoNoNotas, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict182));
        }
    }

    /// <summary>Anulada, rechazada o con la baja en proceso: no se ofrece ninguna acción.</summary>
    [Test]
    public void Anulada_rechazada_o_en_proceso_no_ofrece_acciones()
    {
        var anulada = Factura(Hoy);
        anulada.Estado = EstadoComprobante.Anulado;
        var rechazada = Factura(Hoy);
        rechazada.Estado = EstadoComprobante.Rechazado;
        var enProceso = new SituacionComprobanteDatos(1, EstadoEnvioLote.Enviado, "RA-20261227-1", null, 0, 0);

        var acciones = new[]
        {
            ReglasOperacionesComprobante.Evaluar(anulada, null, Hoy),
            ReglasOperacionesComprobante.Evaluar(rechazada, null, Hoy),
            ReglasOperacionesComprobante.Evaluar(Factura(Hoy), enProceso, Hoy)
        };

        Assert.That(acciones.Select(a => a.PuedeAnular || a.PuedeEmitirNotaCredito || a.PuedeEmitirNotaDebito), Is.All.False);
    }

    /// <summary>Una nota se da de baja dentro del plazo, pero no recibe notas.</summary>
    [Test]
    public void Una_nota_se_da_de_baja_pero_no_recibe_notas()
    {
        var nota = Factura(Hoy);
        nota.TipoDocumento = "07";

        var acciones = ReglasOperacionesComprobante.Evaluar(nota, null, Hoy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(acciones.PuedeAnular, Is.True);
            Assert.That(acciones.PuedeEmitirNotaCredito, Is.False);
            Assert.That(acciones.PuedeEmitirNotaDebito, Is.False);
        }
    }

    /// <summary>Factura aceptada de 100 soles emitida en la fecha indicada.</summary>
    /// <param name="emision">Fecha de emisión.</param>
    /// <returns>La factura.</returns>
    private static Comprobante Factura(DateOnly emision)
    {
        return new Comprobante
        {
            TipoDocumento = "01",
            Estado = EstadoComprobante.Aceptado,
            FechaEmision = emision.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Unspecified),
            Total = 100
        };
    }
}