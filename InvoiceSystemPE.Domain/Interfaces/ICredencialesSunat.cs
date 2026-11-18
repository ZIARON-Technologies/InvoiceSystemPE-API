using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Entrega el usuario SOL y el certificado digital de una empresa. Los secretos nunca están en la base de datos:
/// se leen de user-secrets (local) o de Key Vault (Azure), con los nombres guardados en <see cref="EmpresaCredencial"/>.
/// </summary>
public interface ICredencialesSunat
{
    /// <summary>
    /// Credenciales para el ambiente de la empresa. En beta se usan las de prueba de SUNAT (usuario <c>MODDATOS</c>)
    /// y un certificado de prueba. Devuelve <c>null</c> si la empresa todavía no las tiene configuradas.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CredencialesSunat> ObtenerAsync(Empresa empresa, CancellationToken cancellationToken = default);
}