namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Conteos y cursor del recorrido, sin datos de titulares ni tarjetas.</summary>
public sealed record ResultadoLoteRenovaciones(long Cursor, int Evaluadas, int Verificadas, int Pendientes, int Errores);