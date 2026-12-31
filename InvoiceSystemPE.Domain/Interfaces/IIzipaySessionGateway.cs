using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Prepara una sesión de checkout sin acreditar ni registrar un pago.</summary>
public interface IIzipaySessionGateway
{
    /// <summary>Indica si el adaptador está configurado para pruebas.</summary>
    bool Available();

    /// <summary>Datos públicos para inicializar el formulario de pago.</summary>
    /// <returns>Los datos configurados.</returns>
    IzipayPublicData PublicData();

    /// <summary>Solicita un token temporal de sesión; nunca repetir una respuesta ambigua automáticamente.</summary>
    Task<string> GenerateAsync(string transaction, string order, decimal amount, CancellationToken cancellationToken = default);
}