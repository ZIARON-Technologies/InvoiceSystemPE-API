namespace InvoiceSystemPE.Application.Demo;

/// <summary>Demo sin registro (sección <c>Demo</c>). Apagada por defecto; se enciende en desarrollo y en staging.</summary>
public sealed class OpcionesDemo
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "Demo";

    /// <summary>Permite entrar a la demo desde el inicio de sesión.</summary>
    public bool Habilitada { get; init; }

    /// <summary>Horas que dura cada demo antes de desactivarse.</summary>
    public int HorasVigencia { get; init; } = 24;

    /// <summary>RUC ficticio de la empresa de la demo (el de pruebas de SUNAT beta).</summary>
    public string Ruc { get; init; } = "20000000001";

    /// <summary>Máximo de comprobantes que se pueden emitir en una demo.</summary>
    public int MaximoComprobantes { get; init; } = 50;

    /// <summary>Comprueba que la configuración sea coherente.</summary>
    public void Validar()
    {
        if (HorasVigencia is < 1 or > 72 || MaximoComprobantes is < 1 or > 500 || !Domain.Validacion.Ruc.EsValido(Ruc))
        {
            throw new InvalidOperationException("La sección Demo es inválida: HorasVigencia entre 1 y 72, MaximoComprobantes entre 1 y 500 y un RUC válido.");
        }
    }
}