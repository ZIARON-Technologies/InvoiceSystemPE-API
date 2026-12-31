using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Prueba el intercambio INSTREAM con un servidor local simulado.</summary>
[TestFixture]
public sealed class AnalizadorClamAvTests
{
    /// <summary>Interpreta el resultado sin tratar errores del servidor como archivo seguro.</summary>
    [TestCase("stream: OK", ResultadoAnalisisArchivo.SinDetecciones)]
    [TestCase("stream: ejemplo FOUND", ResultadoAnalisisArchivo.AmenazaDetectada)]
    [TestCase("stream: ERROR", ResultadoAnalisisArchivo.NoDisponible)]
    public async Task Analizador_interpreta_respuesta_del_servidor(string respuesta, ResultadoAnalisisArchivo esperado)
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var escucha = new TcpListener(IPAddress.Loopback, 0);
        escucha.Start();
        try
        {
            var puerto = ((IPEndPoint)escucha.LocalEndpoint).Port;
            var servidor = Task.Run(async () =>
            {
                using var cliente = await escucha.AcceptTcpClientAsync(limite.Token);
                await using var flujo = cliente.GetStream();
                var comando = new byte[10];
                await flujo.ReadExactlyAsync(comando, limite.Token);
                var longitud = new byte[4];
                await flujo.ReadExactlyAsync(longitud, limite.Token);
                var contenido = new byte[BinaryPrimitives.ReadUInt32BigEndian(longitud)];
                await flujo.ReadExactlyAsync(contenido, limite.Token);
                await flujo.ReadExactlyAsync(longitud, limite.Token);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(Encoding.ASCII.GetString(comando), Is.EqualTo("zINSTREAM\0"));
                    Assert.That(contenido, Is.EqualTo(new byte[] { 1, 2, 3 }));
                    Assert.That(BinaryPrimitives.ReadUInt32BigEndian(longitud), Is.Zero);
                }
                await flujo.WriteAsync(Encoding.ASCII.GetBytes(respuesta + "\0"), limite.Token);
            }, limite.Token);
            var opciones = Options.Create(new OpcionesAnalisisArchivos { Habilitado = true, Servidor = IPAddress.Loopback.ToString(), Puerto = puerto, SegundosEspera = 5 });
            var analizador = new AnalizadorClamAv(opciones);

            var resultado = await analizador.AnalizarAsync([1, 2, 3], limite.Token);
            await servidor;

            Assert.That(resultado, Is.EqualTo(esperado));
        }
        finally
        {
            escucha.Stop();
        }
    }

    /// <summary>Sin configuración habilitada no se acepta el archivo.</summary>
    [Test]
    public async Task Sin_analizador_configurado_no_da_resultado_seguro()
    {
        var analizador = new AnalizadorClamAv(Options.Create(new OpcionesAnalisisArchivos()));

        Assert.That(await analizador.AnalizarAsync([1]), Is.EqualTo(ResultadoAnalisisArchivo.NoDisponible));
    }
}