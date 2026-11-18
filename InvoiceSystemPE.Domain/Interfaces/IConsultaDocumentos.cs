namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Datos de una persona o empresa según el padrón público (SUNAT para RUC, RENIEC para DNI).
/// </summary>
/// <param name="Nombre">Razón social (RUC) o nombre completo (DNI).</param>
/// <param name="Direccion">Domicilio fiscal (solo RUC), si lo hay.</param>
/// <param name="Estado">Estado del contribuyente en SUNAT ("ACTIVO", "BAJA DE OFICIO"…), solo RUC.</param>
/// <param name="Condicion">Condición del domicilio ("HABIDO", "NO HABIDO"…), solo RUC.</param>
public sealed record DatosDocumento(string Nombre, string Direccion, string Estado, string Condicion, string Ubigeo = null, string ZonaCodigo = null, string ZonaTipo = null, string Distrito = null, string Provincia = null, string Departamento = null);

/// <summary>
/// Consulta de RUC y DNI en un servicio externo, para no escribir a mano el nombre ni la dirección del cliente.
/// Es una ayuda: si el servicio no está configurado, falla o no encuentra el documento, devuelve <c>null</c> y el
/// usuario escribe los datos. Nunca bloquea la emisión.
/// </summary>
public interface IConsultaDocumentos
{
    /// <summary>Busca el documento; <c>null</c> si no se encontró o el servicio no está disponible.</summary>
    /// <param name="tipoDocumento">Catálogo 06: 6 RUC o 1 DNI (los demás tipos no se consultan).</param>
    /// <param name="numero">Número ya validado.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<DatosDocumento> ConsultarAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default);
}