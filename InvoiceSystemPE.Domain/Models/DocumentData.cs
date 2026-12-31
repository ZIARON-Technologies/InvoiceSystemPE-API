namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Datos de una persona o empresa según el padrón público (SUNAT para RUC, RENIEC para DNI).
/// </summary>
/// <param name="Name">Razón social (RUC) o nombre completo (DNI).</param>
/// <param name="Address">Domicilio fiscal (solo RUC), si lo hay.</param>
/// <param name="Status">Estado del contribuyente en SUNAT ("ACTIVO", "BAJA DE OFICIO"…), solo RUC.</param>
/// <param name="Condition">Condición del domicilio ("HABIDO", "NO HABIDO"…), solo RUC.</param>
/// <param name="Ubigeo">Ubigeo del domicilio del cliente.</param>
/// <param name="ZoneCode">Código de zona del domicilio del cliente.</param>
/// <param name="ZoneType">Tipo de zona del domicilio del cliente.</param>
/// <param name="District">Distrito del domicilio del cliente.</param>
/// <param name="Province">Provincia del domicilio del cliente.</param>
/// <param name="Department">Departamento del domicilio del cliente.</param>
public sealed record DocumentData(string Name, string Address, string Status, string Condition, string Ubigeo = null, string ZoneCode = null, string ZoneType = null, string District = null, string Province = null, string Department = null);