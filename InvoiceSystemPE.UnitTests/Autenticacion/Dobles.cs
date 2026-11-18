using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

/// <summary>
/// Reloj que avanza solo cuando la prueba lo pide.
/// </summary>
internal sealed class RelojFijo(DateTime ahora) : TimeProvider
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Ahora { get; set; } = ahora;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public override DateTimeOffset GetUtcNow()
    {
        return new(Ahora, TimeSpan.Zero);
    }
}

/// <summary>
/// Hash de mentira: suficiente para probar el flujo (el real se prueba aparte).
/// </summary>
internal sealed class HasherFalso : IHasherClave
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    public string Generar(string clave)
    {
        return "hash:" + clave;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="hash">Valor de entrada 'hash'.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    public bool Verificar(string hash, string clave)
    {
        return hash == "hash:" + clave;
    }
}

internal sealed class EmisorFalso(TimeProvider reloj) : IEmisorTokens
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AccesoEmpresa UltimaEmpresa { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid UltimaSesion { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    /// <returns>El resultado de la operación.</returns>
    public TokenAcceso Emitir(Usuario usuario, AccesoEmpresa empresa, Guid sesion)
    {
        UltimaEmpresa = empresa;
        UltimaSesion = sesion;

        return new TokenAcceso($"jwt:{usuario.IdPublico}:{empresa?.IdPublico}", reloj.GetUtcNow().UtcDateTime.AddMinutes(15));
    }
}

/// <summary>
/// Repositorio en memoria con el mismo comportamiento que el de EF Core.
/// </summary>
internal sealed class RepositorioEnMemoria : IRepositorioUsuarios
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<Usuario> Usuarios { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<Cuenta> Cuentas { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<TokenRefresco> Tokens { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<(int UsuarioId, AccesoEmpresa Acceso, DateTime? UltimoUso)> Accesos { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Guardados { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Usuarios.Exists(u => u.Correo == correo));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Usuario> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Usuarios.Find(u => u.Correo == correo));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Usuario> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Usuarios.Find(u => u.IdPublico == idPublico));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default)
    {
        usuario.Id = Usuarios.Count + 1;
        Usuarios.Add(usuario);
        Cuentas.Add(cuenta);
        Guardados++;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<TokenRefresco> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Tokens.Find(t => t.HashToken == hashToken));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    public void AgregarToken(TokenRefresco token)
    {
        token.Id = Tokens.Count + 1;
        Tokens.Add(token);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    public void Agregar(Usuario usuario)
    {
        usuario.Id = Usuarios.Count + 1;
        Usuarios.Add(usuario);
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
    public Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default)
    {
        Tokens.Where(t => t.UsuarioId == usuarioId && t.RevocadoEl is null && t.Id != excepto).ToList().ForEach(t => t.Revocar(ahora, motivo));

        return Task.CompletedTask;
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
        return Task.FromResult(Tokens.Exists(t => t.Sesion == sesion && t.EstaVigente(ahora)));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Accesos.Where(a => a.UsuarioId == usuarioId && a.Acceso.IdPublico == empresaIdPublico).Select(a => a.Acceso).FirstOrDefault());
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Accesos.Where(a => a.UsuarioId == usuarioId && a.Acceso.EmpresaId == empresaId).Select(a => a.Acceso).FirstOrDefault());
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AccesoEmpresa> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(PorUso(usuarioId).FirstOrDefault());
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var i = Accesos.FindIndex(a => a.UsuarioId == usuarioId && a.Acceso.EmpresaId == empresaId);
        if (i >= 0)
        {
            Accesos[i] = Accesos[i] with
            {
                UltimoUso = ahora
            };
        }

        return Task.CompletedTask;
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
    public Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string texto, int top, int saltar = 0, CancellationToken cancellationToken = default)
    {
        var lista = PorUso(usuarioId)
            .Where(a => string.IsNullOrEmpty(texto) || a.Ruc.Contains(texto) || a.RazonSocial.Contains(texto, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Task.FromResult(new PaginaEmpresas(lista.Skip(saltar).Take(top).ToList(), lista.Count));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        Guardados++;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <returns>El resultado de la operación.</returns>
    private IEnumerable<AccesoEmpresa> PorUso(int usuarioId)
    {
        return Accesos.Where(a => a.UsuarioId == usuarioId)
            .OrderBy(a => a.UltimoUso is null).ThenByDescending(a => a.UltimoUso).ThenBy(a => a.Acceso.RazonSocial)
            .Select(a => a.Acceso);
    }
}