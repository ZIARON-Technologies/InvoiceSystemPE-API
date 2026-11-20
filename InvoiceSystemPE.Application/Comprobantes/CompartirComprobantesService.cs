using System.Security.Cryptography;
using System.Text;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>Datos que el panel necesita para abrir WhatsApp con un comprobante compartido.</summary>
public sealed record EnlaceCompartidoComprobante(long Id, string UrlDocumento, string UrlWhatsApp, DateTime ExpiraEl);

/// <summary>Vista mínima, sin datos personales, del comprobante disponible desde un enlace público temporal.</summary>
public sealed record ComprobanteCompartidoPublico(string TipoComprobante, string SerieNumero, DateOnly FechaEmision, string Moneda, decimal Total, DateTime ExpiraEl);

/// <summary>Crea, revoca y consulta enlaces temporales para compartir comprobantes aceptados.</summary>
public interface ICompartirComprobantesService
{
    /// <summary>Crea un enlace temporal y el URL prellenado para WhatsApp.</summary>
    Task<Resultado<EnlaceCompartidoComprobante>> CrearAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Revoca un enlace creado para un comprobante de la empresa activa.</summary>
    Task<Resultado<bool>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid comprobanteIdPublico, long id, CancellationToken cancellationToken = default);

    /// <summary>Consulta el comprobante desde un token público válido.</summary>
    Task<Resultado<ComprobanteCompartidoPublico>> ObtenerPublicoAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>Genera el PDF A4 del comprobante accesible con un token público válido.</summary>
    Task<Resultado<ArchivoDescarga>> DescargarPdfPublicoAsync(string token, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class CompartirComprobantesService(
    IRepositorioComprobantes comprobantes,
    IRepositorioEnlacesCompartirComprobantes enlaces,
    IRepositorioUsuarios usuarios,
    IGeneradorPdfComprobante generadorPdf,
    IRegistroAuditoria auditoria,
    OpcionesCompartirComprobantes opciones,
    TimeProvider reloj) : ICompartirComprobantesService
{
    /// <inheritdoc />
    public async Task<Resultado<EnlaceCompartidoComprobante>> CrearAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default)
    {
        opciones.Validar();
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null || comprobante.EmpresaId != empresaId)
        {
            return Resultado<EnlaceCompartidoComprobante>.NoEncontrado("No encontramos el comprobante.");
        }

        if (comprobante.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return Resultado<EnlaceCompartidoComprobante>.Conflicto("Solo puedes compartir comprobantes aceptados por SUNAT.");
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var enlace = new EnlaceCompartirComprobante
        {
            EmpresaId = empresaId,
            ComprobanteId = comprobante.Id,
            HashToken = Hash(token),
            ExpiraEl = ahora.AddMinutes(opciones.MinutosVigencia)
        };
        enlaces.Agregar(enlace);
        await enlaces.GuardarCambiosAsync(cancellationToken);

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria
        {
            EmpresaId = empresaId,
            UsuarioId = usuario?.Id,
            Accion = "comprobante.enlace-compartido-creado",
            Entidad = nameof(Comprobante),
            EntidadId = comprobante.IdPublico.ToString(),
            Fecha = ahora
        }, cancellationToken);

        var documento = UrlDocumento(token);
        var tipo = ReglasSerie.TiposDocumento.TryGetValue(comprobante.TipoDocumento, out var nombre) ? nombre : "Comprobante electrónico";
        var mensaje = $"{tipo} {comprobante.Serie}-{comprobante.Numero:00000000}: {documento}";
        return Resultado<EnlaceCompartidoComprobante>.Ok(new EnlaceCompartidoComprobante(enlace.Id, documento, opciones.UrlWhatsApp + Uri.EscapeDataString(mensaje), enlace.ExpiraEl));
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid comprobanteIdPublico, long id, CancellationToken cancellationToken = default)
    {
        var enlace = await enlaces.ObtenerAsync(id, cancellationToken);
        var comprobante = await comprobantes.ObtenerAsync(comprobanteIdPublico, cancellationToken);
        if (enlace is null || comprobante is null || enlace.EmpresaId != empresaId || enlace.ComprobanteId != comprobante.Id)
        {
            return Resultado<bool>.NoEncontrado("No encontramos el enlace compartido.");
        }

        if (enlace.RevocadoEl is not null)
        {
            return Resultado<bool>.Conflicto("Este enlace compartido ya fue revocado.");
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        enlace.RevocadoEl = reloj.GetUtcNow().UtcDateTime;
        enlace.RevocadoPor = usuario?.Id;
        await enlaces.GuardarCambiosAsync(cancellationToken);
        return Resultado<bool>.Ok(true);
    }

    /// <inheritdoc />
    public async Task<Resultado<ComprobanteCompartidoPublico>> ObtenerPublicoAsync(string token, CancellationToken cancellationToken = default)
    {
        var enlace = await EnlaceValidoAsync(token, cancellationToken);
        if (enlace is null)
        {
            return Resultado<ComprobanteCompartidoPublico>.NoEncontrado("El enlace no existe, venció o fue revocado.");
        }

        var tipo = ReglasSerie.TiposDocumento.TryGetValue(enlace.Comprobante.TipoDocumento, out var nombre) ? nombre : "Comprobante electrónico";
        return Resultado<ComprobanteCompartidoPublico>.Ok(new ComprobanteCompartidoPublico(tipo, $"{enlace.Comprobante.Serie}-{enlace.Comprobante.Numero:00000000}", DateOnly.FromDateTime(enlace.Comprobante.FechaEmision), enlace.Comprobante.Moneda, enlace.Comprobante.Total, enlace.ExpiraEl));
    }

    /// <inheritdoc />
    public async Task<Resultado<ArchivoDescarga>> DescargarPdfPublicoAsync(string token, CancellationToken cancellationToken = default)
    {
        var enlace = await EnlaceValidoAsync(token, cancellationToken);
        if (enlace is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado("El enlace no existe, venció o fue revocado.");
        }

        var contenido = generadorPdf.Generar(enlace.Comprobante, enlace.Comprobante.Empresa, FormatoPdfComprobante.A4);
        var nombre = $"{enlace.Comprobante.Empresa.Ruc}-{enlace.Comprobante.TipoDocumento}-{enlace.Comprobante.Serie}-{enlace.Comprobante.Numero:00000000}.pdf";
        return Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga(nombre, "application/pdf", contenido));
    }

    private async Task<EnlaceCompartirComprobante> EnlaceValidoAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length != 64)
        {
            return null;
        }

        var enlace = await enlaces.ObtenerPublicoAsync(Hash(token), cancellationToken);
        if (enlace is null || enlace.RevocadoEl is not null || enlace.ExpiraEl <= reloj.GetUtcNow().UtcDateTime || enlace.Comprobante.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return null;
        }

        enlace.Accesos++;
        enlace.UltimoAccesoEl = reloj.GetUtcNow().UtcDateTime;
        await enlaces.GuardarCambiosAsync(cancellationToken);
        return enlace;
    }

    private string UrlDocumento(string token)
    {
        return opciones.UrlAplicacion + opciones.RutaComprobante.Replace("{token}", token, StringComparison.Ordinal);
    }

    private static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}