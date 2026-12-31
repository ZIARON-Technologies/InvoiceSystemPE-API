using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Analiza archivos mediante el protocolo INSTREAM de un servicio clamd privado.</summary>
public sealed class ClamAvScanner(IOptions<FileScanOptions> options) : IFileScanner
{
    /// <summary>Indica si el analizador tiene una configuración válida; no garantiza conectividad.</summary>
    public bool IsConfigured()
    {
        var config = options.Value;
        return config.Enabled && !string.IsNullOrWhiteSpace(config.Server) && config.Port is >= 1 and <= 65535 && config.WaitSeconds > 0;
    }

    /// <summary>Analiza los bytes sin exponerlos en registros ni rutas públicas.</summary>
    public async Task<FileScanResult> ScanAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        var config = options.Value;
        if (!IsConfigured() || content is null || content.Length == 0)
        {
            return FileScanResult.NotAvailable;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(config.WaitSeconds));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(config.Server, config.Port, limit.Token);
            await using var stream = client.GetStream();
            await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), limit.Token);
            var length = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(length, checked((uint)content.Length));
            await stream.WriteAsync(length, limit.Token);
            await stream.WriteAsync(content, limit.Token);
            await stream.WriteAsync(new byte[4], limit.Token);

            var response = new byte[1024];
            var used = 0;
            while (used < response.Length)
            {
                var readItems = await stream.ReadAsync(response.AsMemory(used), limit.Token);
                if (readItems == 0)
                {
                    return FileScanResult.NotAvailable;
                }

                var end = Array.IndexOf(response, (byte)0, used, readItems);
                if (end >= 0)
                {
                    return Interpret(Encoding.ASCII.GetString(response, 0, end));
                }

                used += readItems;
            }
        }
        catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException or ArgumentException or OverflowException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
        }

        return FileScanResult.NotAvailable;
    }

    /// <summary>
    /// Respuesta de ClamAV: "stream: OK" sin detecciones, "stream: ... FOUND" con una amenaza; otra cosa, no disponible.
    /// </summary>
    /// <param name="text">Respuesta del servicio.</param>
    /// <returns>El resultado del análisis.</returns>
    private static FileScanResult Interpret(string text)
    {
        if (text == "stream: OK")
        {
            return FileScanResult.WithoutDetections;
        }

        if (text.StartsWith("stream: ", StringComparison.Ordinal) && text.EndsWith(" FOUND", StringComparison.Ordinal))
        {
            return FileScanResult.DetectedThreat;
        }

        return FileScanResult.NotAvailable;
    }
}