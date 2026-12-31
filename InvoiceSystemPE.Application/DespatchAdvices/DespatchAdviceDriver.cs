namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Conductor principal (transporte privado o guía transportista).</summary>
/// <param name="DocumentType">Catálogo 06 (1 DNI, 4 carné de extranjería, 7 pasaporte).</param>
/// <param name="DocumentNumber">Número de documento.</param>
/// <param name="Names">Nombres del conductor.</param>
/// <param name="Surnames">Apellidos del conductor.</param>
/// <param name="License">Número de licencia de conducir.</param>
public sealed record DespatchAdviceDriver(string DocumentType, string DocumentNumber, string Names, string Surnames, string License);