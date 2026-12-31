namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Datos de un RUC consultados en el padrón de SUNAT, para autocompletar el registro de la empresa.
/// </summary>
/// <param name="Ruc">RUC.</param>
/// <param name="LegalName">Razón social.</param>
/// <param name="Address">Dirección.</param>
/// <param name="Neighborhood">Urbanización o zona.</param>
/// <param name="Ubigeo">Ubigeo (código INEI de 6 dígitos).</param>
/// <param name="District">Distrito.</param>
/// <param name="Province">Provincia.</param>
/// <param name="Department">Departamento.</param>
/// <param name="Status">Estado.</param>
/// <param name="Condition">Condición del domicilio en SUNAT ("HABIDO", "NO HABIDO"…).</param>
public sealed record CompanyRucQuery(string Ruc, string LegalName, string Address, string Neighborhood, string Ubigeo, string District, string Province, string Department, string Status, string Condition);