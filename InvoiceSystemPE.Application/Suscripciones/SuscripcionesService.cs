using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

public sealed record EstadoPlan(string Codigo, string Nombre, EstadoSuscripcion Estado, DateTime? FinPrueba, DateTime? FechaFin, int? MaxEmpresas, int? MaxUsuarios, int? MaxComprobantesMes, bool PermiteApi, int EmpresasUsadas, int UsuariosUsados, int ComprobantesMesUsados);
public interface ISuscripcionesService
{
    Task<Resultado<EstadoPlan>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);
    Task<Resultado<bool>> PuedeCrearEmpresaAsync(int cuentaId, CancellationToken cancellationToken = default);
    Task<Resultado<bool>> PuedeAgregarUsuarioAsync(int cuentaId, CancellationToken cancellationToken = default);
    Task<Resultado<bool>> PuedeEmitirAsync(int empresaId, CancellationToken cancellationToken = default);
    Task<Resultado<bool>> PuedeUsarApiAsync(int empresaId, CancellationToken cancellationToken = default);
}

public sealed class SuscripcionesService(IRepositorioSuscripciones suscripciones, IRepositorioSeguridad seguridad, TimeProvider reloj) : ISuscripcionesService
{
    public async Task<Resultado<EstadoPlan>> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuenta) return Resultado<EstadoPlan>.NoEncontrado("No encontramos la empresa activa.");
        var estado = await EstadoAsync(cuenta, cancellationToken);
        return estado is null ? Resultado<EstadoPlan>.Conflicto("La cuenta no tiene un plan activo.") : Resultado<EstadoPlan>.Ok(estado);
    }
    public async Task<Resultado<bool>> PuedeCrearEmpresaAsync(int cuentaId, CancellationToken cancellationToken = default) => await ValidarAsync(cuentaId, "empresas", cancellationToken);
    public async Task<Resultado<bool>> PuedeAgregarUsuarioAsync(int cuentaId, CancellationToken cancellationToken = default) => await ValidarAsync(cuentaId, "usuarios", cancellationToken);
    public async Task<Resultado<bool>> PuedeEmitirAsync(int empresaId, CancellationToken cancellationToken = default) => await ValidarEmpresaAsync(empresaId, "comprobantes", cancellationToken);
    public async Task<Resultado<bool>> PuedeUsarApiAsync(int empresaId, CancellationToken cancellationToken = default) => await ValidarEmpresaAsync(empresaId, "api", cancellationToken);
    private async Task<Resultado<bool>> ValidarEmpresaAsync(int empresaId, string accion, CancellationToken ct) => await seguridad.CuentaDeEmpresaAsync(empresaId, ct) is { } cuenta ? await ValidarAsync(cuenta, accion, ct) : Resultado<bool>.NoEncontrado("No encontramos la empresa activa.");
    private async Task<Resultado<bool>> ValidarAsync(int cuentaId, string accion, CancellationToken ct)
    {
        var estado = await EstadoAsync(cuentaId, ct);
        if (estado is null || estado.Estado is EstadoSuscripcion.Vencida or EstadoSuscripcion.Cancelada) return Resultado<bool>.Prohibido("Tu plan está vencido o cancelado. Puedes consultar tus comprobantes, pero no realizar esta operación.");
        if (accion == "api" && !estado.PermiteApi) return Resultado<bool>.Prohibido("Tu plan actual no incluye acceso a la API pública.");
        if (accion == "empresas" && estado.MaxEmpresas is { } empresas && estado.EmpresasUsadas >= empresas) return Resultado<bool>.Prohibido("Alcanzaste el límite de empresas de tu plan.");
        if (accion == "usuarios" && estado.MaxUsuarios is { } usuarios && estado.UsuariosUsados >= usuarios) return Resultado<bool>.Prohibido("Alcanzaste el límite de usuarios de tu plan.");
        if (accion == "comprobantes" && estado.MaxComprobantesMes is { } comprobantes && estado.ComprobantesMesUsados >= comprobantes) return Resultado<bool>.Prohibido("Alcanzaste el límite mensual de comprobantes de tu plan.");
        return Resultado<bool>.Ok(true);
    }
    private async Task<EstadoPlan> EstadoAsync(int cuentaId, CancellationToken ct)
    {
        var suscripcion = await suscripciones.VigenteAsync(cuentaId, ct); if (suscripcion is null) return null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var estado = suscripcion.Estado == EstadoSuscripcion.Prueba && suscripcion.FinPrueba is { } fin && fin < ahora ? EstadoSuscripcion.Vencida : suscripcion.Estado;
        var desde = new DateTime(ahora.Year, ahora.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var uso = await suscripciones.ConsumosAsync(cuentaId, desde, ct); var plan = suscripcion.Plan;
        return new EstadoPlan(plan.Codigo, plan.Nombre, estado, suscripcion.FinPrueba, suscripcion.FechaFin, plan.MaxEmpresas, plan.MaxUsuarios, plan.MaxComprobantesMes, plan.PermiteApi, uso.Empresas, uso.Usuarios, uso.ComprobantesMes);
    }
}