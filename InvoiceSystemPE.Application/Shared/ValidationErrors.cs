using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Application.Shared;

/// <summary>Errores por campo y sus códigos de mensaje estables.</summary>
public sealed class ValidationErrors : Dictionary<string, string>
{
    private readonly Dictionary<string, string[]> _messageCodes = [];

    /// <summary>Códigos de los mensajes registrados por campo.</summary>
    public IReadOnlyDictionary<string, string[]> MessageCodes
    {
        get
        {
            return _messageCodes;
        }
    }

    /// <summary>Reemplaza el error de un campo y actualiza su código asociado.</summary>
    public void SetError(string field, string message, string messageCode)
    {
        this[field] = message;
        if (messageCode is null)
        {
            _messageCodes.Remove(field);
        }
        else
        {
            _messageCodes[field] = [messageCode];
        }
    }

    /// <summary>Registra el primer error de un campo y su código asociado.</summary>
    public void AddError(string field, string message, string messageCode = null)
    {
        if (TryAdd(field, message))
        {
            var code = messageCode ?? AppResponseCodes.FindMessageCode(message);
            if (code is not null)
            {
                _messageCodes[field] = [code];
            }
        }
    }
}