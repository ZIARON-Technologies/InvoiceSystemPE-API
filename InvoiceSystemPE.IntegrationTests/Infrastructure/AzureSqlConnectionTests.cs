using Microsoft.Data.SqlClient;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Conexión a Azure SQL sin contraseña: la aplicación entra con su identidad administrada mediante
/// <c>Authentication=Active Directory Default</c> en la cadena de conexión. Desde SqlClient 7, esa autenticación solo
/// existe si está el paquete <c>Microsoft.Data.SqlClient.Extensions.Azure</c>; sin él, la API no podría conectarse en
/// Azure aunque en local funcione.
/// </summary>
[TestFixture]
public class AzureSqlConnectionTests
{
    /// <summary>Los métodos de Microsoft Entra que usan la nube y el desarrollo local tienen proveedor registrado.</summary>
    /// <param name="method">Método de autenticación de la cadena de conexión.</param>
    [TestCase(SqlAuthenticationMethod.ActiveDirectoryDefault)]
    [TestCase(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity)]
    public void Authentication_of_enters_has_provider(SqlAuthenticationMethod method)
    {
        Assert.That(SqlAuthenticationProvider.GetProvider(method), Is.Not.Null);
    }
}