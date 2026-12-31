namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Bien trasladado informado al crear una GRE.</summary>
/// <param name="Code">Código interno del bien (opcional).</param>
/// <param name="Description">Descripción del bien.</param>
/// <param name="UnitOfMeasure">Unidad de medida (catálogo 03; NIU por defecto).</param>
/// <param name="Quantity">Cantidad trasladada.</param>
public sealed record DespatchAdviceItemData(string Code, string Description, string UnitOfMeasure, decimal Quantity);