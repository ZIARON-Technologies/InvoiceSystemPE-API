using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Security;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

internal sealed class FakeTokenIssuer(TimeProvider clock) : ITokenIssuer
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public CompanyAccess LastCompany { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid LastSession { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="session">Valor de entrada 'session'.</param>
    /// <param name="reauthenticatedAt">Fecha (UTC) de la última reautenticación, si la hubo.</param>
    /// <returns>El resultado de la operación.</returns>
    public AccessToken Issue(AppUser user, CompanyAccess company, Guid session, DateTime? reauthenticatedAt = null)
    {
        LastCompany = company;
        LastSession = session;
        LastReauthentication = reauthenticatedAt;

        return new AccessToken($"jwt:{user.PublicId}:{company?.PublicId}", clock.GetUtcNow().UtcDateTime.AddMinutes(15));
    }

    /// <summary>Marca de reautenticación del último token emitido.</summary>
    public DateTime? LastReauthentication { get; private set; }
}