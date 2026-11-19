namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Opciones no sensibles del segundo factor TOTP (sección <c>Mfa</c>).</summary>
public sealed class OpcionesMfa
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Mfa";

    /// <summary>Nombre con el que la cuenta aparece en la aplicación autenticadora (parámetro <c>issuer</c>).</summary>
    public string Emisor { get; init; } = null!;

    /// <summary>Minutos que tiene el usuario para escribir el código después de la contraseña.</summary>
    public int MinutosDesafio { get; init; }

    /// <summary>Códigos incorrectos que admite un desafío antes de anularse.</summary>
    public int IntentosDesafio { get; init; }

    /// <summary>Minutos para escanear el QR y confirmar el primer código.</summary>
    public int MinutosConfiguracion { get; init; }

    /// <summary>Cantidad de códigos de recuperación que se entregan al activar MFA.</summary>
    public int CantidadCodigosRecuperacion { get; init; }

    /// <summary>Comprueba que la configuración sea coherente y segura.</summary>
    public void Validar()
    {
        if (string.IsNullOrWhiteSpace(Emisor) || Emisor.Contains(':') || MinutosDesafio is < 1 or > 15 || IntentosDesafio is < 3 or > 10
            || MinutosConfiguracion is < 5 or > 60 || CantidadCodigosRecuperacion is < 5 or > 20)
        {
            throw new InvalidOperationException("La sección Mfa contiene valores inválidos (Emisor sin ':', MinutosDesafio 1-15, IntentosDesafio 3-10, MinutosConfiguracion 5-60, CantidadCodigosRecuperacion 5-20).");
        }
    }
}