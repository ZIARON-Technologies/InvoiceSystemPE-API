using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Validacion;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Empresas;

/// <summary>
/// Datos de la empresa que se pueden registrar o editar. El RUC no se edita.
/// </summary>
public sealed record DatosEmpresa(
    string Ruc,
    string RazonSocial,
    string NombreComercial,
    string Direccion,
    string Urbanizacion,
    string Ubigeo,
    string Correo,
    string Telefono,
    string CuentaDetracciones = null);

public sealed record EmpresaDetalle(
    Guid IdPublico,
    string Ruc,
    string RazonSocial,
    string NombreComercial,
    string Direccion,
    string Urbanizacion,
    string Ubigeo,
    string Departamento,
    string Provincia,
    string Distrito,
    string Correo,
    string Telefono,
    string Ambiente,
    bool ConfiguracionCompleta,
    string CuentaDetracciones);

public sealed record ConsultaRucEmpresa(string Ruc, string RazonSocial, string Direccion, string Urbanizacion, string Ubigeo, string Distrito, string Provincia, string Departamento, string Estado, string Condicion);

public interface IEmpresasService
{
    Task<ApiResponse<ConsultaRucEmpresa>> ConsultarRucAsync(string ruc, CancellationToken cancellationToken = default);
    /// <summary>
    /// Registra una empresa en la cuenta del usuario, que queda como su administrador.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<EmpresaDetalle>> RegistrarAsync(Guid usuarioIdPublico, DatosEmpresa datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<EmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<EmpresaDetalle>> ActualizarAsync(int empresaId, DatosEmpresa datos, CancellationToken cancellationToken = default);

    /// <summary>Da de baja el propio acceso sin eliminar los documentos históricos de la empresa.</summary>
    Task<ApiResponse<bool>> SalirAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Desactiva globalmente una empresa. Solo la persona propietaria de la cuenta puede hacerlo.</summary>
    Task<ApiResponse<bool>> DesactivarAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class EmpresasService(IRepositorioEmpresas empresas, IRepositorioUsuarios usuarios, IUbigeos ubigeos, ISuscripcionesService suscripciones, IConsultaDocumentos consultaDocumentos, TimeProvider reloj, OpcionesPrueba opcionesPrueba, IRepositorioSuscripciones planes, IRepositorioSeguridad seguridad, IRegistroAuditoria auditoria) : IEmpresasService
{

    public async Task<ApiResponse<ConsultaRucEmpresa>> ConsultarRucAsync(string ruc, CancellationToken cancellationToken = default)
    {
        var limpio = (ruc ?? string.Empty).Trim();
        if (!Ruc.EsValido(limpio))
        {
            return ApiResponse<ConsultaRucEmpresa>.Invalid("ruc", AppResponseMessages.BusinessErrors.Validation045, AppResponseCodes.Messages.BusinessErrors.Validation045);
        }

        var datos = await consultaDocumentos.ConsultarAsync("6", limpio, cancellationToken);
        if (datos is null)
        {
            return ApiResponse<ConsultaRucEmpresa>.NotFound(AppResponseMessages.BusinessErrors.NotFound007, AppResponseCodes.Messages.BusinessErrors.NotFound007);
        }

        // Solo una zona de tipo urbanización se guarda como urbanización de la empresa.
        var urbanizacion = datos.ZonaCodigo?.Equals("URB.", StringComparison.OrdinalIgnoreCase) == true ? datos.ZonaTipo : null;

        return ApiResponse<ConsultaRucEmpresa>.Ok(new ConsultaRucEmpresa(limpio, datos.Nombre, datos.Direccion, urbanizacion,
            datos.Ubigeo, datos.Distrito, datos.Provincia, datos.Departamento, datos.Estado, datos.Condicion), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<EmpresaDetalle>> RegistrarAsync(Guid usuarioIdPublico, DatosEmpresa datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var ruc = (datos.Ruc ?? string.Empty).Trim();
        var errores = new ValidationErrors();
        if (!Ruc.EsValido(ruc))
        {
            errores.AddError("ruc", ruc.Length == 11 ? AppResponseMessages.CompanyValidation.InvalidRucChecksum : AppResponseMessages.CompanyValidation.InvalidRucLength,
                ruc.Length == 11 ? AppResponseCodes.Messages.CompanyValidation.InvalidRucChecksum : AppResponseCodes.Messages.CompanyValidation.InvalidRucLength);
        }

        var (ubigeo, erroresDatos) = await ValidarAsync(datos, cancellationToken);
        foreach (var (campo, mensaje) in erroresDatos)
        {
            errores.AddError(campo, mensaje, erroresDatos.MessageCodes.TryGetValue(campo, out var codigos) ? codigos.FirstOrDefault() : null);
        }

        if (errores.Count > 0)
        {
            return ApiResponse<EmpresaDetalle>.Invalid(errores);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null)
        {
            return ApiResponse<EmpresaDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound008, AppResponseCodes.Messages.BusinessErrors.NotFound008);
        }

        // Las personas invitadas pueden crear una cuenta propia con la misma prueba que el registro.
        var cuenta = await empresas.ObtenerCuentaPropiaAsync(usuario.Id, cancellationToken);
        cuenta ??= await usuarios.EjecutarConBloqueoAsync(usuario, async () =>
        {
            if (!usuario.Activo)
            {
                return null;
            }

            var existente = await empresas.ObtenerCuentaPropiaAsync(usuario.Id, cancellationToken);
            if (existente is not null)
            {
                return existente;
            }

            var nueva = await CuentaEnPrueba.CrearAsync(usuario, opcionesPrueba, planes, reloj, cancellationToken);
            empresas.AgregarCuenta(nueva, new CuentaUsuario { Usuario = usuario, UsuarioId = usuario.Id, EsPropietario = true });
            await empresas.GuardarCambiosAsync(cancellationToken);
            return nueva;
        }, cancellationToken);

        if (cuenta is null || !cuenta.Activo || !usuario.Activo)
        {
            return ApiResponse<EmpresaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden001, AppResponseCodes.Messages.BusinessErrors.Forbidden001);
        }

        async Task<ApiResponse<EmpresaDetalle>> RegistrarEmpresaAsync()
        {
            if (!await empresas.CuentaPropiaActivaAsync(cuenta.Id, usuario.Id, cancellationToken))
            {
                return ApiResponse<EmpresaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden001, AppResponseCodes.Messages.BusinessErrors.Forbidden001);
            }

            if (cuenta.Id != 0 && await empresas.ExisteRucEnCuentaAsync(cuenta.Id, ruc, cancellationToken))
            {
                return ApiResponse<EmpresaDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict016, AppResponseCodes.Messages.BusinessErrors.Conflict016);
            }

            if (cuenta.Id != 0)
            {
                var permitido = await suscripciones.PuedeCrearEmpresaAsync(cuenta.Id, cancellationToken);
                if (!permitido.Status)
                {
                    return ApiResponse<EmpresaDetalle>.Forbidden(permitido.Message, permitido.MessageCode);
                }
            }

            PerfilesPredefinidos.Completar(cuenta);
            var administrador = cuenta.Perfiles.First(p => p.EsAdministrador && p.Nombre == Permisos.PerfilAdministrador);

            var empresa = new Empresa { Cuenta = cuenta, Ruc = ruc };
            Aplicar(empresa, datos, ubigeo);
            empresas.Agregar(empresa, new EmpresaUsuario
            {
                Usuario = usuario,
                UsuarioId = usuario.Id,
                Perfil = administrador,
                UltimoUso = reloj.GetUtcNow().UtcDateTime
            });
            await empresas.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarAsync(new Domain.Entities.Auditoria
            {
                Accion = AccionesAuditoria.EmpresaRegistrada,
                CuentaId = empresa.CuentaId,
                EmpresaId = empresa.Id,
                UsuarioId = usuario.Id,
                Entidad = nameof(Empresa),
                EntidadId = empresa.IdPublico.ToString(),
                Detalle = System.Text.Json.JsonSerializer.Serialize(new { empresa.Ruc })
            }, cancellationToken);

            return ApiResponse<EmpresaDetalle>.Ok(Mapear(empresa), AppResponseMessages.Operations.CompanyCreated, AppResponseCodes.Messages.Operations.CompanyCreated);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuenta.Id, RegistrarEmpresaAsync, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<EmpresaDetalle>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (empresaId == 0)
        {
            return ApiResponse<EmpresaDetalle>.Forbidden(AppResponseMessages.Error.CompanyRequired, AppResponseCodes.Messages.Error.CompanyRequired);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);

        return empresa is null ? ApiResponse<EmpresaDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009) : ApiResponse<EmpresaDetalle>.Ok(Mapear(empresa), AppResponseMessages.Operations.CompanyRetrieved, AppResponseCodes.Messages.Operations.CompanyRetrieved);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<EmpresaDetalle>> ActualizarAsync(int empresaId, DatosEmpresa datos, CancellationToken cancellationToken = default)
    {
        var (ubigeo, errores) = await ValidarAsync(datos, cancellationToken);
        if (errores.Count > 0)
        {
            return ApiResponse<EmpresaDetalle>.Invalid(errores);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<EmpresaDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009);
        }

        Aplicar(empresa, datos, ubigeo);
        await empresas.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.EmpresaActualizada, empresa.Id, nameof(Empresa), empresa.IdPublico.ToString(), new { empresa.Ruc }, cancellationToken);

        return ApiResponse<EmpresaDetalle>.Ok(Mapear(empresa), AppResponseMessages.Operations.CompanyUpdated, AppResponseCodes.Messages.Operations.CompanyUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> SalirAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
            }

            var acceso = await empresas.ObtenerAccesoAsync(empresaId, usuarioIdPublico, cancellationToken);
            if (acceso is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
            }

            if (acceso.Perfil.EsAdministrador && await empresas.ContarAdministradoresActivosAsync(empresaId, cancellationToken) <= 1)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict017, AppResponseCodes.Messages.BusinessErrors.Conflict017);
            }

            acceso.Activo = false;
            acceso.BajaEl = reloj.GetUtcNow().UtcDateTime;
            await empresas.GuardarCambiosAsync(cancellationToken);
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.EmpresaAbandonada, empresaId, nameof(EmpresaUsuario), usuarioIdPublico.ToString(), null, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> DesactivarAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden002, AppResponseCodes.Messages.BusinessErrors.Forbidden002);
        }

        return await empresas.DesactivarConAuditoriaAsync(empresaId, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken)
            ? ApiResponse<bool>.Ok(true)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict018, AppResponseCodes.Messages.BusinessErrors.Conflict018);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(Ubigeo Ubigeo, ValidationErrors Errores)> ValidarAsync(DatosEmpresa datos, CancellationToken cancellationToken)
    {
        var errores = new ValidationErrors();
        Requerido(errores, "razonSocial", datos.RazonSocial, 200, AppResponseMessages.CompanyAndVoucher.RequiredLegalName, AppResponseCodes.Messages.CompanyAndVoucher.RequiredLegalName);
        Opcional(errores, "nombreComercial", datos.NombreComercial, 200);
        Requerido(errores, "direccion", datos.Direccion, 250, AppResponseMessages.CompanyAndVoucher.RequiredAddress, AppResponseCodes.Messages.CompanyAndVoucher.RequiredAddress);
        Opcional(errores, "urbanizacion", datos.Urbanizacion, 100);

        var correo = TextHelper.Clean(datos.Correo);
        if (correo is not null && !ReglasCuenta.EsCorreoValido(correo.ToLowerInvariant()))
        {
            errores.AddError("correo", AppResponseMessages.BusinessErrors.Validation046, AppResponseCodes.Messages.BusinessErrors.Validation046);
        }

        var telefono = TextHelper.Clean(datos.Telefono);
        if (telefono is not null && !TextHelper.IsValidPhone(telefono))
        {
            errores.AddError("telefono", AppResponseMessages.BusinessErrors.Validation047, AppResponseCodes.Messages.BusinessErrors.Validation047);
        }

        var cuenta = TextHelper.Clean(datos.CuentaDetracciones);
        if (cuenta is not null && !CuentaDetraccionesValida(cuenta))
        {
            errores.AddError("cuentaDetracciones", AppResponseMessages.BusinessErrors.Validation048, AppResponseCodes.Messages.BusinessErrors.Validation048);
        }

        var codigo = (datos.Ubigeo ?? string.Empty).Trim();
        var ubigeo = codigo.Length == 6 ? await ubigeos.ObtenerAsync(codigo, cancellationToken) : null;
        if (ubigeo is null)
        {
            errores.AddError("ubigeo", AppResponseMessages.BusinessErrors.Validation049, AppResponseCodes.Messages.BusinessErrors.Validation049);
        }

        return (ubigeo, errores);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <param name="campo">Valor de entrada 'campo'.</param>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    /// <param name="mensaje">Valor de entrada 'mensaje'.</param>
    /// <param name="messageCode">Código trazable del mensaje requerido.</param>
    private static void Requerido(ValidationErrors errores, string campo, string valor, int maximo, string mensaje, string messageCode)
    {
        var limpio = TextHelper.Clean(valor);
        if (limpio is null)
        {
            errores.AddError(campo, mensaje, messageCode);
        }
        else
        {
            if (limpio.Length > maximo)
            {
                errores.AddError(campo, AppResponseMessages.Dynamic.MaximumCharacters(maximo), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <param name="campo">Valor de entrada 'campo'.</param>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <param name="maximo">Valor de entrada 'maximo'.</param>
    private static void Opcional(ValidationErrors errores, string campo, string valor, int maximo)
    {
        if (TextHelper.Clean(valor) is { Length: var largo } && largo > maximo)
        {
            errores.AddError(campo, AppResponseMessages.Dynamic.MaximumCharacters(maximo), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="ubigeo">Valor de entrada 'ubigeo'.</param>
    private static void Aplicar(Empresa empresa, DatosEmpresa datos, Ubigeo ubigeo)
    {
        empresa.RazonSocial = TextHelper.Clean(datos.RazonSocial);
        empresa.NombreComercial = TextHelper.Clean(datos.NombreComercial);
        empresa.Direccion = TextHelper.Clean(datos.Direccion);
        empresa.Urbanizacion = TextHelper.Clean(datos.Urbanizacion);
        empresa.Ubigeo = ubigeo.Codigo;
        empresa.Departamento = ubigeo.Departamento;
        empresa.Provincia = ubigeo.Provincia;
        empresa.Distrito = ubigeo.Distrito;
        empresa.Correo = TextHelper.Clean(datos.Correo)?.ToLowerInvariant();
        empresa.Telefono = TextHelper.Clean(datos.Telefono);
        empresa.CuentaDetracciones = TextHelper.Clean(datos.CuentaDetracciones);
    }

    /// <summary>
    /// Indica si el número de la cuenta de detracciones tiene un formato admitido (números y guiones, hasta 30).
    /// </summary>
    /// <param name="cuenta">Número de cuenta sin espacios al inicio ni al final.</param>
    /// <returns>True si es válido.</returns>
    private static bool CuentaDetraccionesValida(string cuenta)
    {
        return cuenta.Length is >= 5 and <= 30 && char.IsAsciiDigit(cuenta[0]) && cuenta.All(c => char.IsAsciiDigit(c) || c == '-');
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static EmpresaDetalle Mapear(Empresa e)
    {
        return new(
        e.IdPublico, e.Ruc, e.RazonSocial, e.NombreComercial, e.Direccion, e.Urbanizacion, e.Ubigeo,
        e.Departamento, e.Provincia, e.Distrito, e.Correo, e.Telefono, e.Ambiente.ToString(), e.ConfiguracionCompleta, e.CuentaDetracciones);
    }
}