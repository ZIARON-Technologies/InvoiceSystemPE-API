using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.UnitTests.DespatchAdvices;

/// <summary>Comprueba la conservación de respuestas de SUNAT en guías de remisión.</summary>
[TestFixture]
public sealed class SunatDespatchAdviceResponseTests
{
    /// <summary>Un rechazo conserva su código y mensaje en la guía y en el resultado.</summary>
    [Test]
    public async Task Query_of_ticket_keeps_code_and_message_of_sunat()
    {
        var despatchAdvice = new DespatchAdvice { Company = new Company(), SunatTicket = "test-ticket", Status = DespatchAdviceStatus.Sent };
        var repository = new DespatchAdviceRepositoryFake(despatchAdvice);
        var service = new DespatchAdviceService(repository, null, null, new FictitiousCredentials(), null, new FictitiousSunat(), null, null, null, null, null, null, null, TimeProvider.System);

        var result = await service.SendAsync(despatchAdvice.PublicId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.Status, Is.EqualTo(DespatchAdviceStatus.Rejected));
            Assert.That(result.Value.SunatCode, Is.EqualTo("3244"));
            Assert.That(result.Value.SunatMessage, Is.EqualTo("Observación de SUNAT para la guía."));
            Assert.That(despatchAdvice.SunatCode, Is.EqualTo(result.Value.SunatCode));
            Assert.That(despatchAdvice.SunatMessage, Is.EqualTo(result.Value.SunatMessage));
            Assert.That(repository.Saved, Is.True);
        }
    }

    private sealed class DespatchAdviceRepositoryFake(DespatchAdvice despatchAdvice) : IDespatchAdviceRepository
    {
        /// <summary>Indica si se guardaron los cambios de la guía.</summary>
        public bool Saved { get; private set; }

        /// <summary>El comprobante con sus ítems, cuotas, empresa y credencial (con seguimiento de cambios), o <c>null</c>.</summary>
        /// <param name="publicId">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<DespatchAdvice> GetForSendAsync(Guid publicId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(publicId == despatchAdvice.PublicId ? despatchAdvice : null);
        }

        /// <summary>
        /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
        /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            Saved = true;
            return Task.FromResult(true);
        }

        /// <summary>Lista GRE de la empresa activa.</summary>
        public Task<(List<DespatchAdvice> Items, int Total)> SearchAsync(DespatchAdviceType? type, DespatchAdviceStatus? status, DateOnly? from, DateOnly? until, string search, int page, int size, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Detalle con ítems, cuotas y estado en SUNAT.
        /// </summary>
        /// <param name="publicId">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<DespatchAdvice> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Guía de la empresa activa registrada con esa clave de idempotencia, o null.</summary>
        public Task<DespatchAdvice> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Comprobantes (su <c>PublicId</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
        /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
        /// </summary>
        /// <param name="nowUtc">Valor de entrada 'nowUtc'.</param>
        /// <param name="max">Valor de entrada 'max'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<List<Guid>> ListBySendAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Agrega una nueva guía.</summary>
        public void Add(DespatchAdvice despatchAdvice)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FictitiousCredentials : ISunatCredentials
    {
        /// <summary>
        /// Credenciales para el ambiente de la empresa. En beta se usan las de prueba de SUNAT (usuario <c>MODDATOS</c>)
        /// y un certificado de prueba. Devuelve <c>null</c> si la empresa todavía no las tiene configuradas.
        /// </summary>
        /// <param name="company">Valor de entrada 'company'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<SunatCredentials> GetAsync(Company company, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new SunatCredentials(null, null, null));
        }
    }

    private sealed class FictitiousSunat : ISunatDespatchAdviceService
    {
        /// <summary>Consulta el procesamiento y CDR de un ticket GRE: siempre responde con una observación.</summary>
        /// <param name="company">Empresa emisora.</param>
        /// <param name="ticket">Ticket de la guía.</param>
        /// <param name="credentials">Credenciales SUNAT de la empresa.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>La respuesta simulada de SUNAT.</returns>
        public Task<SunatResponse> QueryAsync(Company company, string ticket, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new SunatResponse(SubmissionResult.Rejected, "3244", "Observación de SUNAT para la guía.", null, [], null, 10));
        }

        /// <summary>No se usa en estas pruebas.</summary>
        /// <param name="company">Empresa emisora.</param>
        /// <param name="document">Guía firmada.</param>
        /// <param name="credentials">Credenciales SUNAT de la empresa.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>Nunca devuelve: lanza <see cref="NotSupportedException"/>.</returns>
        public Task<SunatResponse> SendAsync(Company company, SignedDocument document, SunatCredentials credentials, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}