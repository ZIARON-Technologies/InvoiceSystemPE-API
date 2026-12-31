using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Suscripciones;

/// <summary>Comprueba la recepción segura y limitada de archivos de pago.</summary>
[TestFixture]
public sealed class CargaVoucherTests
{
    /// <summary>La longitud declarada no permite superar el límite real del contenido.</summary>
    [Test]
    public async Task Contenido_mayor_al_declarado_no_supera_limite()
    {
        var servicio = new VouchersTransferenciaService(null, null, null, null, null, null, null, null, new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 10 }, null, null);
        await using var contenido = new MemoryStream(new byte[11]);
        var carga = new CargaVoucher(contenido, 5, Guid.NewGuid(), true, "{}");

        var resultado = await servicio.RegistrarCargaAsync(1, Guid.NewGuid(), Guid.NewGuid(), carga);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.HttpStatusCode, Is.EqualTo(400));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.HttpErrors.Message006));
        }
    }

    /// <summary>Las condiciones mal formadas devuelven un error controlado antes de procesar el archivo.</summary>
    [Test]
    public async Task Condiciones_invalidas_devuelven_error_catalogado()
    {
        var servicio = new VouchersTransferenciaService(null, null, null, null, null, null, null, null, new OpcionesTransferencia { Habilitado = true, MaxBytesVoucher = 10 }, null, null);
        await using var contenido = new MemoryStream(new byte[2]);
        var carga = new CargaVoucher(contenido, 2, Guid.NewGuid(), true, "{");

        var resultado = await servicio.RegistrarCargaAsync(1, Guid.NewGuid(), Guid.NewGuid(), carga);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.HttpStatusCode, Is.EqualTo(400));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.HttpErrors.Message005));
            Assert.That(contenido.Position, Is.Zero);
        }
    }
}