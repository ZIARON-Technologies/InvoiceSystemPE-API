using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Resultado de la autenticación 3DS que entrega la librería del proveedor en el navegador. No se guarda ni se registra.
/// </summary>
/// <param name="Eci">eci.</param>
/// <param name="Xid">xid.</param>
/// <param name="Cavv">cavv.</param>
/// <param name="VersionProtocolo">protocolVersion.</param>
/// <param name="IdTransaccionServidorDirectorio">directoryServerTransactionId.</param>
public sealed record DatosAutenticacion3DS(string Eci, string Xid, string Cavv, string VersionProtocolo, string IdTransaccionServidorDirectorio)
{
    /// <summary>Largo máximo aceptado para cada valor.</summary>
    public const int LargoMaximo = 200;

    /// <summary>
    /// Comprueba que los cinco valores existan, sean texto ASCII visible sin espacios ni comillas y no pasen del largo máximo.
    /// No interpreta su contenido: eso lo valida el proveedor.
    /// </summary>
    /// <returns>Verdadero si el formato es aceptable.</returns>
    public bool FormatoValido()
    {
        return new[] { Eci, Xid, Cavv, VersionProtocolo, IdTransaccionServidorDirectorio }.All(v => !string.IsNullOrEmpty(v) && v.Length <= LargoMaximo && v.All(c => c is > ' ' and < '\u007f' and not '"' and not '\'' and not '\\'));
    }

    /// <summary>Representación segura para diagnósticos.</summary>
    /// <returns>Texto sin los valores.</returns>
    public override string ToString()
    {
        return AppResponseMessages.ProtectedDescriptions.ThreeDsData;
    }
}