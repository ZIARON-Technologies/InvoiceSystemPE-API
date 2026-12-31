using Microsoft.Data.SqlClient;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Conexión a Azure SQL sin contraseña: la aplicación entra con su identidad administrada mediante
/// <c>Authentication=Active Directory Default</c> en la cadena de conexión. Desde SqlClient 7, esa autenticación solo
/// existe si está el paquete <c>Microsoft.Data.SqlClient.Extensions.Azure</c>; sin él, la API no podría conectarse en
/// Azure aunque en local funcione.
/// </summary>
[TestFixture]
public class ConexionSqlAzureTests
{
    /// <summary>Los métodos de Microsoft Entra que usan la nube y el desarrollo local tienen proveedor registrado.</summary>
    /// <param name="metodo">Método de autenticación de la cadena de conexión.</param>
    [TestCase(SqlAuthenticationMethod.ActiveDirectoryDefault)]
    [TestCase(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity)]
    public void Autenticacion_de_Entra_tiene_proveedor(SqlAuthenticationMethod metodo)
    {
        Assert.That(SqlAuthenticationProvider.GetProvider(metodo), Is.Not.Null);
    }
}