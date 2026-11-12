using System.Reflection;

namespace InvoiceSystemPE.UnitTests.Architecture;

/// <summary>
/// Reglas de Clean Architecture: las capas internas no pueden depender de las externas.
/// Si alguien agrega una referencia prohibida, estas pruebas fallan en el pull request.
/// </summary>
[TestFixture]
public class LayerDependencyTests
{
    private static readonly string[] SoloCommon = ["InvoiceSystemPE.Common"];

    private static IEnumerable<string> ReferencedProjects(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(n => n.StartsWith("InvoiceSystemPE.", StringComparison.Ordinal));

    [Test]
    public void Domain_solo_depende_de_Common()
    {
        var refs = ReferencedProjects(Domain.AssemblyReference.Assembly);
        Assert.That(refs, Is.SubsetOf(SoloCommon));
    }

    [Test]
    public void Common_no_depende_de_ningun_otro_proyecto()
    {
        var refs = ReferencedProjects(Common.AssemblyReference.Assembly);
        Assert.That(refs, Is.Empty);
    }

    [TestCase("InvoiceSystemPE.Infrastructure")]
    [TestCase("InvoiceSystemPE.Sunat")]
    [TestCase("InvoiceSystemPE.Documents")]
    [TestCase("InvoiceSystemPE.WebAPI")]
    [TestCase("InvoiceSystemPE.Worker")]
    public void Application_no_depende_de_capas_externas(string forbidden)
    {
        var refs = ReferencedProjects(Application.AssemblyReference.Assembly);
        Assert.That(refs, Does.Not.Contain(forbidden));
    }

    [TestCase("InvoiceSystemPE.Infrastructure")]
    [TestCase("InvoiceSystemPE.Documents")]
    [TestCase("InvoiceSystemPE.Application")]
    public void Sunat_no_depende_de_otras_capas_externas(string forbidden)
    {
        var refs = ReferencedProjects(Sunat.AssemblyReference.Assembly);
        Assert.That(refs, Does.Not.Contain(forbidden));
    }
}