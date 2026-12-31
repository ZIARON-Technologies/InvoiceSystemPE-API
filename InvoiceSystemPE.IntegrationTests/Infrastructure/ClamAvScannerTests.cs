using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Prueba el intercambio INSTREAM con un servidor local simulado.</summary>
[TestFixture]
public sealed class ClamAvScannerTests
{
    /// <summary>Interpreta el resultado sin tratar errores del servidor como archivo seguro.</summary>
    [TestCase("stream: OK", FileScanResult.WithoutDetections)]
    [TestCase("stream: ejemplo FOUND", FileScanResult.DetectedThreat)]
    [TestCase("stream: ERROR", FileScanResult.NotAvailable)]
    public async Task Scanner_interprets_response_of_server(string response, FileScanResult expected)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var listens = new TcpListener(IPAddress.Loopback, 0);
        listens.Start();
        try
        {
            var port = ((IPEndPoint)listens.LocalEndpoint).Port;
            var server = Task.Run(async () =>
            {
                using var customer = await listens.AcceptTcpClientAsync(limit.Token);
                await using var flow = customer.GetStream();
                var command = new byte[10];
                await flow.ReadExactlyAsync(command, limit.Token);
                var length = new byte[4];
                await flow.ReadExactlyAsync(length, limit.Token);
                var content = new byte[BinaryPrimitives.ReadUInt32BigEndian(length)];
                await flow.ReadExactlyAsync(content, limit.Token);
                await flow.ReadExactlyAsync(length, limit.Token);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(Encoding.ASCII.GetString(command), Is.EqualTo("zINSTREAM\0"));
                    Assert.That(content, Is.EqualTo(new byte[] { 1, 2, 3 }));
                    Assert.That(BinaryPrimitives.ReadUInt32BigEndian(length), Is.Zero);
                }
                await flow.WriteAsync(Encoding.ASCII.GetBytes(response + "\0"), limit.Token);
            }, limit.Token);
            var options = Options.Create(new FileScanOptions { Enabled = true, Server = IPAddress.Loopback.ToString(), Port = port, WaitSeconds = 5 });
            var scanner = new ClamAvScanner(options);

            var result = await scanner.ScanAsync([1, 2, 3], limit.Token);
            await server;

            Assert.That(result, Is.EqualTo(expected));
        }
        finally
        {
            listens.Stop();
        }
    }

    /// <summary>Sin configuración habilitada no se acepta el archivo.</summary>
    [Test]
    public async Task Without_scanner_configured_not_gives_result_safe()
    {
        var scanner = new ClamAvScanner(Options.Create(new FileScanOptions()));

        Assert.That(await scanner.ScanAsync([1]), Is.EqualTo(FileScanResult.NotAvailable));
    }
}