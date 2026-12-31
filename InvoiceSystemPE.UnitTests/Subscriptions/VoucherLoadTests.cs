using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.Subscriptions;

/// <summary>Comprueba la recepción segura y limitada de archivos de pago.</summary>
[TestFixture]
public sealed class VoucherLoadTests
{
    /// <summary>La longitud declarada no permite superar el límite real del contenido.</summary>
    [Test]
    public async Task Content_greater_to_declared_not_exceeds_limit()
    {
        var service = new TransferVoucherService(null, null, null, null, null, null, null, null, new TransferOptions { Enabled = true, MaxBytesVoucher = 10 }, null, null);
        await using var content = new MemoryStream(new byte[11]);
        var load = new VoucherLoad(content, 5, Guid.NewGuid(), true, "{}");

        var result = await service.RegisterLoadAsync(1, Guid.NewGuid(), Guid.NewGuid(), load);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.HttpStatusCode, Is.EqualTo(400));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.HttpErrors.Message006));
        }
    }

    /// <summary>Las condiciones mal formadas devuelven un error controlado antes de procesar el archivo.</summary>
    [Test]
    public async Task Terms_invalid_return_error_cataloged()
    {
        var service = new TransferVoucherService(null, null, null, null, null, null, null, null, new TransferOptions { Enabled = true, MaxBytesVoucher = 10 }, null, null);
        await using var content = new MemoryStream(new byte[2]);
        var load = new VoucherLoad(content, 2, Guid.NewGuid(), true, "{");

        var result = await service.RegisterLoadAsync(1, Guid.NewGuid(), Guid.NewGuid(), load);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.HttpStatusCode, Is.EqualTo(400));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.HttpErrors.Message005));
            Assert.That(content.Position, Is.Zero);
        }
    }
}