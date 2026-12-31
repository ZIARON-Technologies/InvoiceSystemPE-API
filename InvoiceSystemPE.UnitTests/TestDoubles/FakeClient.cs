using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Cliente fijo (IP y navegador) para las pruebas.</summary>
internal sealed class FakeClient : ICurrentClient
{
    /// <summary>IP del cliente.</summary>
    public string Ip { get; set; } = "127.0.0.1";

    /// <summary>Plantilla FreeItemValue.</summary>
    public string Browser { get; set; } = "Mozilla/5.0 (Windows NT 10.0) Chrome/130.0";
}