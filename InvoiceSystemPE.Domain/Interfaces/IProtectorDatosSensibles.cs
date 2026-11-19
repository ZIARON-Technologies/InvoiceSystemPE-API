namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Protege secretos que la aplicación debe recuperar, como la semilla TOTP cifrada.</summary>
public interface IProtectorDatosSensibles
{
    /// <summary>Protege un valor antes de persistirlo.</summary>
    string Proteger(string valor);

    /// <summary>Recupera un valor previamente protegido.</summary>
    string Desproteger(string valorProtegido);
}