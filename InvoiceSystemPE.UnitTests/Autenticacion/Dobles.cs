using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

/// <summary>Reloj que avanza solo cuando la prueba lo pide.</summary>
internal sealed class RelojFijo(DateTime ahora) : TimeProvider
{
    public DateTime Ahora { get; set; } = ahora;

    public override DateTimeOffset GetUtcNow() => new(Ahora, TimeSpan.Zero);
}

/// <summary>Hash de mentira: suficiente para probar el flujo (el real se prueba aparte).</summary>
internal sealed class HasherFalso : IHasherClave
{
    public string Generar(string clave) => "hash:" + clave;

    public bool Verificar(string hash, string clave) => hash == "hash:" + clave;
}

internal sealed class EmisorFalso(TimeProvider reloj) : IEmisorTokens
{
    public AccesoEmpresa? UltimaEmpresa { get; private set; }
    public Guid UltimaSesion { get; private set; }

    public TokenAcceso Emitir(Usuario usuario, AccesoEmpresa? empresa, Guid sesion)
    {
        UltimaEmpresa = empresa;
        UltimaSesion = sesion;
        return new TokenAcceso($"jwt:{usuario.IdPublico}:{empresa?.IdPublico}", reloj.GetUtcNow().UtcDateTime.AddMinutes(15));
    }
}

/// <summary>Repositorio en memoria con el mismo comportamiento que el de EF Core.</summary>
internal sealed class RepositorioEnMemoria : IRepositorioUsuarios
{
    public List<Usuario> Usuarios { get; } = [];
    public List<Cuenta> Cuentas { get; } = [];
    public List<TokenRefresco> Tokens { get; } = [];
    public List<(int UsuarioId, AccesoEmpresa Acceso, DateTime? UltimoUso)> Accesos { get; } = [];
    public int Guardados { get; private set; }

    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default) =>
        Task.FromResult(Usuarios.Exists(u => u.Correo == correo));

    public Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default) =>
        Task.FromResult(Usuarios.Find(u => u.Correo == correo));

    public Task<Usuario?> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        Task.FromResult(Usuarios.Find(u => u.IdPublico == idPublico));

    public Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default)
    {
        usuario.Id = Usuarios.Count + 1;
        Usuarios.Add(usuario);
        Cuentas.Add(cuenta);
        Guardados++;
        return Task.CompletedTask;
    }

    public Task<TokenRefresco?> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default) =>
        Task.FromResult(Tokens.Find(t => t.HashToken == hashToken));

    public void AgregarToken(TokenRefresco token)
    {
        token.Id = Tokens.Count + 1;
        Tokens.Add(token);
    }

    public void Agregar(Usuario usuario)
    {
        usuario.Id = Usuarios.Count + 1;
        Usuarios.Add(usuario);
    }

    public Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default)
    {
        Tokens.Where(t => t.UsuarioId == usuarioId && t.RevocadoEl is null && t.Id != excepto).ToList().ForEach(t => t.Revocar(ahora, motivo));
        return Task.CompletedTask;
    }

    public Task<bool> SesionVigenteAsync(Guid sesion, DateTime ahora, CancellationToken cancellationToken = default) =>
        Task.FromResult(Tokens.Exists(t => t.Sesion == sesion && t.EstaVigente(ahora)));

    public Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default) =>
        Task.FromResult(Accesos.Where(a => a.UsuarioId == usuarioId && a.Acceso.IdPublico == empresaIdPublico).Select(a => a.Acceso).FirstOrDefault());

    public Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Accesos.Where(a => a.UsuarioId == usuarioId && a.Acceso.EmpresaId == empresaId).Select(a => a.Acceso).FirstOrDefault());

    public Task<AccesoEmpresa?> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default) =>
        Task.FromResult(PorUso(usuarioId).FirstOrDefault());

    public Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var i = Accesos.FindIndex(a => a.UsuarioId == usuarioId && a.Acceso.EmpresaId == empresaId);
        if (i >= 0)
        {
            Accesos[i] = Accesos[i] with { UltimoUso = ahora };
        }

        return Task.CompletedTask;
    }

    public Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string? texto, int top, int saltar = 0, CancellationToken cancellationToken = default)
    {
        var lista = PorUso(usuarioId)
            .Where(a => string.IsNullOrEmpty(texto) || a.Ruc.Contains(texto) || a.RazonSocial.Contains(texto, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(new PaginaEmpresas(lista.Skip(saltar).Take(top).ToList(), lista.Count));
    }

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        Guardados++;
        return Task.CompletedTask;
    }

    private IEnumerable<AccesoEmpresa> PorUso(int usuarioId) =>
        Accesos.Where(a => a.UsuarioId == usuarioId)
            .OrderBy(a => a.UltimoUso is null).ThenByDescending(a => a.UltimoUso).ThenBy(a => a.Acceso.RazonSocial)
            .Select(a => a.Acceso);
}