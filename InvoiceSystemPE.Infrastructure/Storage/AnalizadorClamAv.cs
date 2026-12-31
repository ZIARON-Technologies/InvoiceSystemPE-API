using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Analiza archivos mediante el protocolo INSTREAM de un servicio clamd privado.</summary>
public sealed class AnalizadorClamAv(IOptions<OpcionesAnalisisArchivos> opciones) : IAnalizadorArchivos
{
    /// <inheritdoc />
    public bool EstaConfigurado()
    {
        var config = opciones.Value;
        return config.Habilitado && !string.IsNullOrWhiteSpace(config.Servidor) && config.Puerto is >= 1 and <= 65535 && config.SegundosEspera > 0;
    }

    /// <inheritdoc />
    public async Task<ResultadoAnalisisArchivo> AnalizarAsync(byte[] contenido, CancellationToken cancellationToken = default)
    {
        var config = opciones.Value;
        if (!EstaConfigurado() || contenido is null || contenido.Length == 0)
        {
            return ResultadoAnalisisArchivo.NoDisponible;
        }

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(config.SegundosEspera));
        try
        {
            using var cliente = new TcpClient();
            await cliente.ConnectAsync(config.Servidor, config.Puerto, limite.Token);
            await using var flujo = cliente.GetStream();
            await flujo.WriteAsync("zINSTREAM\0"u8.ToArray(), limite.Token);
            var longitud = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(longitud, checked((uint)contenido.Length));
            await flujo.WriteAsync(longitud, limite.Token);
            await flujo.WriteAsync(contenido, limite.Token);
            await flujo.WriteAsync(new byte[4], limite.Token);

            var respuesta = new byte[1024];
            var usados = 0;
            while (usados < respuesta.Length)
            {
                var leidos = await flujo.ReadAsync(respuesta.AsMemory(usados), limite.Token);
                if (leidos == 0)
                {
                    return ResultadoAnalisisArchivo.NoDisponible;
                }

                var fin = Array.IndexOf(respuesta, (byte)0, usados, leidos);
                if (fin >= 0)
                {
                    return Interpretar(Encoding.ASCII.GetString(respuesta, 0, fin));
                }

                usados += leidos;
            }
        }
        catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException or ArgumentException or OverflowException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
        }

        return ResultadoAnalisisArchivo.NoDisponible;
    }

    /// <summary>
    /// Respuesta de ClamAV: "stream: OK" sin detecciones, "stream: ... FOUND" con una amenaza; otra cosa, no disponible.
    /// </summary>
    /// <param name="texto">Respuesta del servicio.</param>
    /// <returns>El resultado del análisis.</returns>
    private static ResultadoAnalisisArchivo Interpretar(string texto)
    {
        if (texto == "stream: OK")
        {
            return ResultadoAnalisisArchivo.SinDetecciones;
        }

        if (texto.StartsWith("stream: ", StringComparison.Ordinal) && texto.EndsWith(" FOUND", StringComparison.Ordinal))
        {
            return ResultadoAnalisisArchivo.AmenazaDetectada;
        }

        return ResultadoAnalisisArchivo.NoDisponible;
    }
}