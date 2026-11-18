namespace InvoiceSystemPE.Application.Comun;

/// <summary>
/// Por qué no se pudo hacer una operación. La API lo traduce a su código HTTP.
/// </summary>
public enum TipoError
{
    /// <summary>
    /// Datos que no cumplen las reglas (detalle por campo). HTTP 400.
    /// </summary>
    Invalido = 1,
    /// <summary>
    /// HTTP 404.
    /// </summary>
    NoEncontrado,
    /// <summary>
    /// Ya existe o choca con otro registro. HTTP 409.
    /// </summary>
    Conflicto,
    /// <summary>
    /// No está permitido (aunque los datos sean válidos). HTTP 403.
    /// </summary>
    Prohibido
}

/// <summary>
/// Resultado de un caso de uso: el valor, o el error con un mensaje claro para el usuario.
/// </summary>
public sealed class Resultado<T>
{
    private Resultado(T valor, TipoError? error, string mensaje, IReadOnlyDictionary<string, string> errores)
    {
        Valor = valor;
        Error = error;
        Mensaje = mensaje;
        Errores = errores ?? new Dictionary<string, string>();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public T Valor
    {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public TipoError? Error
    {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Mensaje
    {
        get;
    }

    /// <summary>Errores por campo (nombre en camelCase → mensaje) cuando el error es <see cref="TipoError.Invalido"/>.</summary>
    public IReadOnlyDictionary<string, string> Errores
    {
        get;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Exito
    {
        get
        {
            return Error is null;
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> Ok(T valor)
    {
        return new(valor, null, null, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> Invalido(IReadOnlyDictionary<string, string> errores)
    {
        return new(default, TipoError.Invalido, "Revisa los datos marcados.", errores);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="campo">Valor de entrada 'campo'.</param>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> Invalido(string campo, string mensaje)
    {
        return Invalido(new Dictionary<string, string> { [campo] = mensaje });
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> NoEncontrado(string mensaje)
    {
        return new(default, TipoError.NoEncontrado, mensaje, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> Conflicto(string mensaje)
    {
        return new(default, TipoError.Conflicto, mensaje, null);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Resultado<T> Prohibido(string mensaje)
    {
        return new(default, TipoError.Prohibido, mensaje, null);
    }
}

/// <summary>
/// Una página de resultados y el total de coincidencias.
/// </summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int Tamano);