namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado del análisis de un archivo recibido.</summary>
public enum ResultadoAnalisisArchivo
{
    /// <summary>El analizador informó que no detectó amenazas.</summary>
    SinDetecciones,

    /// <summary>El analizador detectó una amenaza.</summary>
    AmenazaDetectada,

    /// <summary>No fue posible obtener un resultado confiable.</summary>
    NoDisponible
}