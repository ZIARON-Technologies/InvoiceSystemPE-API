using InvoiceSystemPE.Application.GuiasRemision;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.UnitTests.GuiasRemision;

/// <summary>Comprueba la conservación de respuestas de SUNAT en guías de remisión.</summary>
[TestFixture]
public sealed class RespuestaSunatGuiaTests
{
    /// <summary>Un rechazo conserva su código y mensaje en la guía y en el resultado.</summary>
    [Test]
    public async Task Consulta_de_ticket_conserva_codigo_y_mensaje_de_sunat()
    {
        var guia = new GuiaRemision { Empresa = new Empresa(), TicketSunat = "ticket-prueba", Estado = EstadoGuiaRemision.Enviada };
        var repositorio = new RepositorioGuia(guia);
        var servicio = new GuiasRemisionService(repositorio, null, null, new CredencialesFicticias(), null, new SunatFicticia(), null, null, null, null, null, null, null, TimeProvider.System);

        var resultado = await servicio.EnviarAsync(guia.IdPublico);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.True);
            Assert.That(resultado.Value.Estado, Is.EqualTo(EstadoGuiaRemision.Rechazada));
            Assert.That(resultado.Value.SunatCodigo, Is.EqualTo("3244"));
            Assert.That(resultado.Value.SunatMensaje, Is.EqualTo("Observación de SUNAT para la guía."));
            Assert.That(guia.SunatCodigo, Is.EqualTo(resultado.Value.SunatCodigo));
            Assert.That(guia.SunatMensaje, Is.EqualTo(resultado.Value.SunatMensaje));
            Assert.That(repositorio.Guardado, Is.True);
        }
    }

    private sealed class RepositorioGuia(GuiaRemision guia) : IRepositorioGuiasRemision
    {
        /// <summary>Indica si se guardaron los cambios de la guía.</summary>
        public bool Guardado { get; private set; }

        /// <inheritdoc />
        public Task<GuiaRemision> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(idPublico == guia.IdPublico ? guia : null);
        }

        /// <inheritdoc />
        public Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default)
        {
            Guardado = true;
            return Task.FromResult(true);
        }

        /// <inheritdoc />
        public Task<(List<GuiaRemision> Items, int Total)> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<GuiaRemision> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<GuiaRemision> ObtenerPorClaveAsync(string claveIdempotencia, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<List<Guid>> ListarPorEnviarAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public void Agregar(GuiaRemision guia)
        {
            throw new NotSupportedException();
        }

    }

    private sealed class CredencialesFicticias : ICredencialesSunat
    {
        /// <inheritdoc />
        public Task<CredencialesSunat> ObtenerAsync(Empresa empresa, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new CredencialesSunat(null, null, null));
        }
    }

    private sealed class SunatFicticia : IServicioGreSunat
    {
        /// <inheritdoc />
        public Task<RespuestaSunat> ConsultarAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RespuestaSunat(ResultadoEnvio.Rechazado, "3244", "Observación de SUNAT para la guía.", null, [], null, 10));
        }

        /// <inheritdoc />
        public Task<RespuestaSunat> EnviarAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

    }
}