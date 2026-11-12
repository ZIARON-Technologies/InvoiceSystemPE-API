namespace InvoiceSystemPE.Application.Comun;

/// <summary>Por qué no se pudo hacer una operación. La API lo traduce a su código HTTP.</summary>
public enum TipoError
{
    /// <summary>Datos que no cumplen las reglas (detalle por campo). HTTP 400.</summary>
    Invalido = 1,
    /// <summary>HTTP 404.</summary>
    NoEncontrado,
    /// <summary>Ya existe o choca con otro registro. HTTP 409.</summary>
    Conflicto,
    /// <summary>No está permitido (aunque los datos sean válidos). HTTP 403.</summary>
    Prohibido
}

/// <summary>Resultado de un caso de uso: el valor, o el error con un mensaje claro para el usuario.</summary>
public sealed class Resultado<T>
{
    private Resultado(T? valor, TipoError? error, string? mensaje, IReadOnlyDictionary<string, string>? errores)
    {
        Valor = valor;
        Error = error;
        Mensaje = mensaje;
        Errores = errores ?? new Dictionary<string, string>();
    }

    public T? Valor { get; }
    public TipoError? Error { get; }
    public string? Mensaje { get; }
    /// <summary>Errores por campo (nombre en camelCase → mensaje) cuando el error es <see cref="TipoError.Invalido"/>.</summary>
    public IReadOnlyDictionary<string, string> Errores { get; }
    public bool Exito => Error is null;

    public static Resultado<T> Ok(T valor) => new(valor, null, null, null);
    public static Resultado<T> Invalido(IReadOnlyDictionary<string, string> errores) => new(default, TipoError.Invalido, "Revisa los datos marcados.", errores);
    public static Resultado<T> Invalido(string campo, string mensaje) => Invalido(new Dictionary<string, string> { [campo] = mensaje });
    public static Resultado<T> NoEncontrado(string mensaje) => new(default, TipoError.NoEncontrado, mensaje, null);
    public static Resultado<T> Conflicto(string mensaje) => new(default, TipoError.Conflicto, mensaje, null);
    public static Resultado<T> Prohibido(string mensaje) => new(default, TipoError.Prohibido, mensaje, null);
}

/// <summary>Una página de resultados y el total de coincidencias.</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int Tamano);