using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Application.Suscripciones;

public sealed record EstadoPlan(string Codigo, string Nombre, EstadoSuscripcion Estado, DateTime? FinPrueba, DateTime? FechaFin, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, int EmpresasUsadas, int UsuariosUsados, int ComprobantesMesUsados, int? LimitePruebaComprobantes, int? ComprobantesPruebaUsados);
public sealed record PlanDisponible(string Codigo, string Nombre, string Descripcion, decimal PrecioMensual, decimal PrecioAnual, bool Recomendado, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, IReadOnlyList<string> Beneficios);
public interface ISuscripcionesService
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<EstadoPlan>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);
    /// <summary>Lista los planes comerciales activos sin revelar datos de otras cuentas.</summary>
    Task<IReadOnlyList<PlanDisponible>> ListarPlanesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> PuedeCrearEmpresaAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="usuarioId">Persona que recibirá el acceso, o <see langword="null"/> si es nueva.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> PuedeAgregarUsuarioAsync(int cuentaId, int? usuarioId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> PuedeEmitirAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<bool>> PuedeUsarApiAsync(int empresaId, CancellationToken cancellationToken = default);
}

public sealed class SuscripcionesService(IRepositorioSuscripciones suscripciones, IRepositorioSeguridad seguridad, TimeProvider reloj) : ISuscripcionesService
{
    /// <summary>
    /// Identifica la capacidad de crear empresas según el plan contratado.
    /// </summary>
    private const string AccionEmpresas = "empresas";

    /// <summary>
    /// Identifica la capacidad de agregar usuarios según el plan contratado.
    /// </summary>
    private const string AccionUsuarios = "usuarios";

    /// <summary>
    /// Identifica la capacidad de emitir comprobantes según el plan contratado.
    /// </summary>
    private const string AccionComprobantes = "comprobantes";

    /// <summary>
    /// Identifica la capacidad de consumir la API pública según el plan contratado.
    /// </summary>
    private const string AccionApi = "api";

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlanDisponible>> ListarPlanesAsync(CancellationToken cancellationToken = default)
    {
        var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
        return [.. planes.Select(p => new PlanDisponible(p.Codigo, p.Nombre, p.Descripcion, p.PrecioMensual, p.PrecioAnual, p.Recomendado, p.MaxEmpresas, p.MaxUsuarios, p.MaxComprobantesMes, p.PermiteApi, [.. p.Beneficios.OrderBy(b => b.Orden).Select(b => b.Texto)]))];
    }


    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<EstadoPlan>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuenta)
        {
            return Resultado<EstadoPlan>.NoEncontrado("No encontramos la empresa activa.");
        }
        var estado = await EstadoAsync(cuenta, cancellationToken);

        return estado is null ? Resultado<EstadoPlan>.Conflicto("La cuenta no tiene un plan activo.") : Resultado<EstadoPlan>.Ok(estado);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> PuedeCrearEmpresaAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return await ValidarAsync(cuentaId, AccionEmpresas, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="usuarioId">Persona que recibirá el acceso, o <see langword="null"/> si es nueva.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> PuedeAgregarUsuarioAsync(int cuentaId, int? usuarioId, CancellationToken cancellationToken = default)
    {
        var yaUsaCupo = usuarioId is { } id && await suscripciones.UsuarioUsaCupoAsync(cuentaId, id, cancellationToken);

        return await ValidarAsync(cuentaId, AccionUsuarios, cancellationToken, yaUsaCupo);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> PuedeEmitirAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return await ValidarEmpresaAsync(empresaId, AccionComprobantes, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<bool>> PuedeUsarApiAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return await ValidarEmpresaAsync(empresaId, AccionApi, cancellationToken);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="accion">Valor de entrada 'accion'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Resultado<bool>> ValidarEmpresaAsync(int empresaId, string accion, CancellationToken ct)
    {
        return await seguridad.CuentaDeEmpresaAsync(empresaId, ct) is { } cuenta ? await ValidarAsync(cuenta, accion, ct) : Resultado<bool>.NoEncontrado("No encontramos la empresa activa.");
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="accion">Valor de entrada 'accion'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <param name="usuarioYaIncluido">Indica si el usuario ya consume un cupo de la cuenta.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Resultado<bool>> ValidarAsync(int cuentaId, string accion, CancellationToken ct, bool usuarioYaIncluido = false)
    {
        var estado = await EstadoAsync(cuentaId, ct);
        if (estado is null || estado.Estado is not (EstadoSuscripcion.Prueba or EstadoSuscripcion.Activa))
        {
            return Resultado<bool>.Prohibido("Tu plan está vencido, cancelado o suspendido. Puedes consultar tus comprobantes, pero no realizar esta operación.");
        }

        if (accion == AccionApi && (estado.Estado == EstadoSuscripcion.Prueba || !estado.PermiteApi))
        {
            return Resultado<bool>.Prohibido("Tu plan actual no incluye acceso a la API pública.");
        }

        if (accion == AccionEmpresas && estado.MaxEmpresas is { } empresas && estado.EmpresasUsadas >= empresas)
        {
            return Resultado<bool>.Prohibido("Alcanzaste el límite de empresas de tu plan.");
        }

        if (accion == AccionUsuarios && !usuarioYaIncluido && estado.MaxUsuarios is { } usuarios && estado.UsuariosUsados >= usuarios)
        {
            return Resultado<bool>.Prohibido("Alcanzaste el límite de usuarios de tu plan.");
        }

        if (accion == AccionComprobantes && estado.MaxComprobantesMes is { } comprobantes && estado.ComprobantesMesUsados >= comprobantes)
        {
            return Resultado<bool>.Prohibido("Alcanzaste el límite mensual de comprobantes de tu plan.");
        }

        if (accion == AccionComprobantes && estado.Estado == EstadoSuscripcion.Prueba && estado.LimitePruebaComprobantes is { } limitePrueba && estado.ComprobantesPruebaUsados >= limitePrueba)
        {
            return Resultado<bool>.Prohibido("Alcanzaste el límite de comprobantes de tu período de prueba.");
        }

        return Resultado<bool>.Ok(true);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<EstadoPlan> EstadoAsync(int cuentaId, CancellationToken ct)
    {
        var suscripcion = await suscripciones.VigenteAsync(cuentaId, ct);
        if (suscripcion is null)
        {
            return null;
        }
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vencida = suscripcion.Estado switch
        {
            EstadoSuscripcion.Prueba => suscripcion.FinPrueba is not { } finPrueba || finPrueba <= ahora,
            EstadoSuscripcion.Activa => suscripcion.FechaFin is { } fin && fin <= ahora,
            _ => false
        };
        var estado = suscripcion.Estado;
        if (suscripcion.PeriodoContratado?.BloqueadoPorPago == true)
        {
            estado = EstadoSuscripcion.Suspendida;
        }
        else if (vencida)
        {
            estado = EstadoSuscripcion.Vencida;
        }

        var (desde, hasta) = HoraPeru.MesActualUtc(reloj);
        var uso = await suscripciones.ConsumosAsync(cuentaId, desde, hasta, ct);
        int? usadosEnPrueba = null;
        if (suscripcion.Estado == EstadoSuscripcion.Prueba && suscripcion.LimitePruebaComprobantes is not null)
        {
            var consumoPrueba = await suscripciones.ConsumosAsync(cuentaId, suscripcion.FechaInicio, ahora.AddTicks(1), ct);
            usadosEnPrueba = consumoPrueba.ComprobantesMes;
        }
        var plan = suscripcion.Plan;

        var periodo = suscripcion.PeriodoContratado;

        return periodo is null
            ? new EstadoPlan(plan.Codigo, plan.Nombre, estado, suscripcion.FinPrueba, suscripcion.FechaFin, plan.MaxEmpresas, plan.MaxUsuarios, plan.MaxComprobantesMes, suscripcion.Estado != EstadoSuscripcion.Prueba && plan.PermiteApi, uso.Empresas, uso.Usuarios, uso.ComprobantesMes, suscripcion.LimitePruebaComprobantes, usadosEnPrueba)
            : new EstadoPlan(periodo.CodigoPlan, periodo.NombrePlan, estado, suscripcion.FinPrueba, suscripcion.FechaFin, periodo.MaxEmpresas, periodo.MaxUsuarios, periodo.MaxComprobantesMes, suscripcion.Estado != EstadoSuscripcion.Prueba && periodo.PermiteApi, uso.Empresas, uso.Usuarios, uso.ComprobantesMes, suscripcion.LimitePruebaComprobantes, usadosEnPrueba);
    }
}