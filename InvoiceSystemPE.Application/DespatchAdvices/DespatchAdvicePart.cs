namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Persona o empresa que participa en el traslado (destinatario, proveedor, comprador, remitente o pagador).</summary>
/// <param name="DocumentType">Catálogo 06: 6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte.</param>
/// <param name="DocumentNumber">Número de documento.</param>
/// <param name="Name">Nombre o razón social.</param>
public sealed record DespatchAdvicePart(string DocumentType, string DocumentNumber, string Name);