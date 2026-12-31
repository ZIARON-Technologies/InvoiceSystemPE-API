namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Condiciones del catálogo que se desean actualizar y versión observada.</summary>
public sealed record CambiosPlanComercial(string Nombre, string Descripcion, decimal PrecioMensual, decimal PrecioAnual, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, bool Activo, DateTime? VersionEsperada);