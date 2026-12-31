namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Analiza contenido antes de aceptarlo como evidencia privada.</summary>
public interface IAnalizadorArchivos
{
    /// <summary>Indica si el analizador tiene una configuración válida; no garantiza conectividad.</summary>
    bool EstaConfigurado();

    /// <summary>Analiza los bytes sin exponerlos en registros ni rutas públicas.</summary>
    Task<ResultadoAnalisisArchivo> AnalizarAsync(byte[] contenido, CancellationToken cancellationToken = default);
}