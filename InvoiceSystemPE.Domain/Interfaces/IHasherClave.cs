namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Hash de contraseñas con sal (nunca se guarda ni se registra la contraseña).
/// </summary>
public interface IHasherClave
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    string Generar(string clave);

    /// <summary>
    /// Indica si la contraseña coincide con el hash guardado.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    bool Verificar(string hash, string clave);
}