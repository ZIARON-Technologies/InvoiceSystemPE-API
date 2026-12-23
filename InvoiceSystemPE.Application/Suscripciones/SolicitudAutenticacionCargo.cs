using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>
/// Continuación de un cargo de prueba después del desafío 3DS: el mismo token y dispositivo del primer cargo y los cinco
/// valores que entrega la librería Culqi3DS. Nada de esto se guarda ni se registra.
/// </summary>
public sealed class SolicitudAutenticacionCargo
{
    /// <summary>Mismo token temporal del primer cargo.</summary>
    public string Token { get; set; }

    /// <summary>Mismo identificador de dispositivo del primer cargo.</summary>
    public string DispositivoId { get; set; }

    /// <summary>eci.</summary>
    public string Eci { get; set; }

    /// <summary>xid.</summary>
    public string Xid { get; set; }

    /// <summary>cavv.</summary>
    public string Cavv { get; set; }

    /// <summary>protocolVersion.</summary>
    public string VersionProtocolo { get; set; }

    /// <summary>directoryServerTransactionId.</summary>
    public string IdTransaccionServidorDirectorio { get; set; }

    /// <summary>Representación sin información sensible.</summary>
    /// <returns>Texto protegido.</returns>
    public override string ToString()
    {
        return AppResponseMessages.ProtectedDescriptions.AuthenticationRequest;
    }
}