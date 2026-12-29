using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Usuarios, sesiones y accesos a empresas. Las consultas a <see cref="EmpresaUsuario"/> ignoran el filtro por
/// empresa activa a propósito: aquí se busca entre TODAS las empresas del usuario, siempre filtrando por él.
/// </summary>
public sealed class UsuariosRepository(AppDbContext db) : IRepositorioUsuarios
{
    /// <inheritdoc />
    public async Task RevocarSesionAsync(int usuarioId, Guid sesion, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var tokens = await db.TokensRefresco.Where(x => x.UsuarioId == usuarioId && x.Sesion == sesion && x.RevocadoEl == null).ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revocar(ahora, MotivoRevocacion.CierreSesion);
        }
    }

    /// <inheritdoc />
    public Task RecargarTokenAsync(TokenRefresco token, CancellationToken cancellationToken = default)
    {
        return db.Entry(token).ReloadAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ConsumirIntervaloTotpAsync(Usuario usuario, long intervalo, CancellationToken cancellationToken = default)
    {
        var secreto = usuario.SecretoTotpProtegido;
        var consulta = db.Usuarios.Where(x => x.Id == usuario.Id && x.Activo && x.MfaHabilitado && x.SecretoTotpProtegido == secreto
            && (x.UltimoIntervaloTotpAceptado == null || x.UltimoIntervaloTotpAceptado < intervalo));
        if (db.Database.IsRelational())
        {
            if (await consulta.ExecuteUpdateAsync(x => x.SetProperty(u => u.UltimoIntervaloTotpAceptado, intervalo), cancellationToken) != 1)
            {
                return false;
            }

            var propiedad = db.Entry(usuario).Property(x => x.UltimoIntervaloTotpAceptado);
            propiedad.CurrentValue = intervalo;
            propiedad.OriginalValue = intervalo;
            propiedad.IsModified = false;
            return true;
        }

        var vigente = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (vigente is null)
        {
            return false;
        }

        vigente.UltimoIntervaloTotpAceptado = intervalo;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<T> EjecutarConBloqueoAsync<T>(Usuario usuario, Func<Task<T>> operacion, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message056);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            var existe = await db.Usuarios.FromSql($"SELECT * FROM [Usuario] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {usuario.Id}").AsNoTracking().AnyAsync(cancellationToken);
            if (!existe)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message057);
            }

            await db.Entry(usuario).ReloadAsync(cancellationToken);
        }

        var resultado = await operacion();
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return resultado;
    }
    /// <summary>
    /// Intercalación sin distinción de mayúsculas ni tildes, para buscar "polleria" y hallar "Pollería".
    /// </summary>
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.AnyAsync(u => u.Correo == correo, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Usuario> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Usuario> ObtenerPorHashConfirmacionCorreoAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.FirstOrDefaultAsync(u => u.HashTokenConfirmacionCorreo == hashToken, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Usuario> ObtenerPorHashRecuperacionClaveAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.FirstOrDefaultAsync(u => u.HashTokenRecuperacionClave == hashToken, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Usuario> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.FirstOrDefaultAsync(u => u.IdPublico == idPublico, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default)
    {
        db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    public void Agregar(Usuario usuario)
    {
        db.Usuarios.Add(usuario);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<TokenRefresco> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.TokensRefresco.Include(t => t.Usuario).FirstOrDefaultAsync(t => t.HashToken == hashToken, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    public void AgregarToken(TokenRefresco token)
    {
        db.TokensRefresco.Add(token);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="motivo">Valor de entrada 'motivo'.</param>
    /// <param name="excepto">Valor de entrada 'excepto'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default)
    {
        var vigentes = await db.TokensRefresco
            .Where(t => t.UsuarioId == usuarioId && t.RevocadoEl == null && t.Id != excepto)
            .ToListAsync(cancellationToken);
        foreach (var token in vigentes)
        {
            token.Revocar(ahora, motivo);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> SesionVigenteAsync(Guid sesion, DateTime ahora, CancellationToken cancellationToken = default)
    {
        return db.TokensRefresco.AnyAsync(t => t.Sesion == sesion && t.RevocadoEl == null && t.Expira > ahora && t.Usuario.Activo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(bool TuvoSesiones, bool NavegadorConocido)> HistorialNavegadorAsync(int usuarioId, string navegador, CancellationToken cancellationToken = default)
    {
        var sesiones = db.TokensRefresco.AsNoTracking().Where(t => t.UsuarioId == usuarioId);
        if (!await sesiones.AnyAsync(cancellationToken))
        {
            return (false, false);
        }

        return (true, navegador is not null && await sesiones.AnyAsync(t => t.Navegador == navegador, cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default)
    {
        return AComoAcceso(await Proyectar(Accesos(usuarioId).Where(a => a.Empresa.IdPublico == empresaIdPublico)).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default)
    {
        return AComoAcceso(await Proyectar(Accesos(usuarioId).Where(a => a.EmpresaId == empresaId)).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<AccesoEmpresa> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        return AComoAcceso(await Proyectar(PorUso(Accesos(usuarioId))).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var acceso = await db.EmpresasUsuarios.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.UsuarioId == usuarioId && a.EmpresaId == empresaId, cancellationToken);
        acceso?.UltimoUso = ahora;
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="saltar">Valor de entrada 'saltar'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string texto, int top, int saltar = 0, CancellationToken cancellationToken = default)
    {
        var consulta = Accesos(usuarioId);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{EscaparLike(texto)}%";
            var buscado = texto.Trim().ToUpperInvariant();
            // La intercalación sin tildes es de SQL Server; la base en memoria de las pruebas compara en mayúsculas.
            consulta = db.Database.IsRelational()
                ? consulta.Where(a =>
                    EF.Functions.Like(a.Empresa.Ruc, patron)
                    || EF.Functions.Like(EF.Functions.Collate(a.Empresa.RazonSocial, SinTildes), patron))
                : consulta.Where(a => a.Empresa.Ruc.Contains(buscado) || a.Empresa.RazonSocial.Contains(buscado, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var filas = await Proyectar(PorUso(consulta).Skip(saltar).Take(top)).ToListAsync(cancellationToken);

        return new PaginaEmpresas([.. filas.Select(f => AComoAcceso(f))], total);
    }

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="cantidad">Cuántas, de la más reciente a la más antigua.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash encontrados.</returns>
    public async Task<IReadOnlyList<string>> ObtenerClavesAnterioresAsync(int usuarioId, int cantidad, CancellationToken cancellationToken = default)
    {
        return await db.ClavesAnteriores.AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.ReemplazadaEl)
            .ThenByDescending(c => c.Id)
            .Take(cantidad)
            .Select(c => c.PasswordHash)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Guarda la contraseña que se reemplaza y borra las más antiguas, para conservar solo <paramref name="conservar"/>
    /// (contando la que se agrega). Los cambios se guardan con <see cref="GuardarCambiosAsync"/>.
    /// </summary>
    /// <param name="clave">Contraseña reemplazada.</param>
    /// <param name="conservar">Cuántas contraseñas anteriores se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando quedan marcadas para guardar.</returns>
    public async Task AgregarClaveAnteriorAsync(ClaveAnterior clave, int conservar, CancellationToken cancellationToken = default)
    {
        var sobrantes = await db.ClavesAnteriores
            .Where(c => c.UsuarioId == clave.UsuarioId)
            .OrderByDescending(c => c.ReemplazadaEl)
            .ThenByDescending(c => c.Id)
            .Skip(Math.Max(conservar - 1, 0))
            .ToListAsync(cancellationToken);
        db.ClavesAnteriores.RemoveRange(sobrantes);
        db.ClavesAnteriores.Add(clave);
    }

    /// <summary>
    /// Guarda en la base los cambios pendientes del usuario y sus datos relacionados.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se guardan los cambios.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Accesos activos del usuario a empresas activas.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <returns>El resultado de la operación.</returns>
    private IQueryable<EmpresaUsuario> Accesos(int usuarioId)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.UsuarioId == usuarioId && a.Usuario.Activo && a.Activo && a.BajaEl == null && a.Empresa.Activo && a.Empresa.Cuenta.Activo);
    }

    /// <summary>
    /// Las usadas más recientemente primero; las nunca usadas, por razón social.
    /// </summary>
    /// <param name="consulta">Valor de entrada 'consulta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IOrderedQueryable<EmpresaUsuario> PorUso(IQueryable<EmpresaUsuario> consulta)
    {
        return consulta.OrderBy(a => a.UltimoUso == null).ThenByDescending(a => a.UltimoUso).ThenBy(a => a.Empresa.RazonSocial);
    }

    private sealed record FilaAcceso(int EmpresaId, Guid IdPublico, string Ruc, string RazonSocial, string Perfil, bool EsAdministrador, List<string> Permisos,
        bool EsPropietario, bool ConfiguracionCompleta);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="consulta">Valor de entrada 'consulta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IQueryable<FilaAcceso> Proyectar(IQueryable<EmpresaUsuario> consulta)
    {
        return consulta.Select(a => new FilaAcceso(a.EmpresaId, a.Empresa.IdPublico, a.Empresa.Ruc, a.Empresa.RazonSocial,
            a.Perfil.Nombre, a.Perfil.EsAdministrador, a.Perfil.Permisos.Select(p => p.Permiso).ToList(),
            a.Empresa.Cuenta.Usuarios.Any(u => u.UsuarioId == a.UsuarioId && u.EsPropietario),
            a.Empresa.Series.Any(s => s.Activo) && a.Empresa.Credencial != null && a.Empresa.Credencial.UsuarioSol != null
                && a.Empresa.Credencial.SecretoClaveSol != null && a.Empresa.Credencial.SecretoCertificado != null
                && a.Empresa.Credencial.CertificadoVence != null));
    }

    /// <summary>
    /// El perfil administrador tiene todos los permisos, también los que se agreguen después.
    /// </summary>
    /// <param name="f">Valor de entrada 'f'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static AccesoEmpresa AComoAcceso(FilaAcceso f)
    {
        if (f is null)
        {
            return null;
        }

        IReadOnlyList<string> permisos = f.EsAdministrador ? Permisos.Todos : [.. Permisos.Todos.Where(f.Permisos.Contains)];

        return new AccesoEmpresa(f.EmpresaId, f.IdPublico, f.Ruc, f.RazonSocial, f.Perfil, permisos)
        {
            EsPropietario = f.EsPropietario,
            ConfiguracionCompleta = f.ConfiguracionCompleta
        };
    }

    /// <summary>
    /// Evita que %, _ o [ escritos por el usuario actúen como comodines.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string EscaparLike(string texto)
    {
        return texto.Replace("[", "[[]", StringComparison.Ordinal).Replace("%", "[%]", StringComparison.Ordinal).Replace("_", "[_]", StringComparison.Ordinal);
    }
}