using System.Reflection;

namespace InvoiceSystemPE.UnitTests.Architecture;

/// <summary>
/// Reglas de Clean Architecture: las capas internas no pueden depender de las externas.
/// Si alguien agrega una referencia prohibida, estas pruebas fallan en el pull request.
/// </summary>
[TestFixture]
public class LayerDependencyTests
{

    /// <summary>
    /// Almacena el estado asociado a CommonOnly.
    /// </summary>
    private static readonly string[] CommonOnly = ["InvoiceSystemPE.Common"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="assembly">Valor de entrada 'assembly'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IEnumerable<string> ReferencedProjects(Assembly assembly)
    {
        return assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => n.StartsWith("InvoiceSystemPE.", StringComparison.Ordinal));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Domain_only_depends_of_common()
    {
        var refs = ReferencedProjects(typeof(Domain.Entities.Document).Assembly);
        Assert.That(refs, Is.SubsetOf(CommonOnly));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Common_not_depends_of_no_other_project()
    {
        var refs = ReferencedProjects(typeof(Common.Catalogs.DocumentType).Assembly);
        Assert.That(refs, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="forbidden">Valor de entrada 'forbidden'.</param>
    [TestCase("InvoiceSystemPE.Infrastructure")]
    [TestCase("InvoiceSystemPE.Sunat")]
    [TestCase("InvoiceSystemPE.Documents")]
    [TestCase("InvoiceSystemPE.WebAPI")]
    [TestCase("InvoiceSystemPE.Worker")]
    public void Application_not_depends_of_layers_external(string forbidden)
    {
        var refs = ReferencedProjects(typeof(Application.Panel.PanelService).Assembly);
        Assert.That(refs, Does.Not.Contain(forbidden));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="forbidden">Valor de entrada 'forbidden'.</param>
    [TestCase("InvoiceSystemPE.Infrastructure")]
    [TestCase("InvoiceSystemPE.Documents")]
    [TestCase("InvoiceSystemPE.Application")]
    public void Sunat_not_depends_of_other_layers_external(string forbidden)
    {
        var refs = ReferencedProjects(typeof(Sunat.Errors.SunatResponseCodes).Assembly);
        Assert.That(refs, Does.Not.Contain(forbidden));
    }
}