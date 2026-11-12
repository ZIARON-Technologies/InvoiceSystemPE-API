namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Hash de contraseñas con sal (nunca se guarda ni se registra la contraseña).</summary>
public interface IHasherClave
{
    string Generar(string clave);

    /// <summary>Indica si la contraseña coincide con el hash guardado.</summary>
    bool Verificar(string hash, string clave);
}