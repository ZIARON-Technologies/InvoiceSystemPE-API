using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;

using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

/// <summary>Catálogo de planes de prueba para el registro de cuentas.</summary>
internal sealed class PlanesPruebaEnMemoria : IRepositorioSuscripciones
{
    public Task<bool> CreditoObservadoAsync(int cuentaId, long periodoId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<Plan> Planes { get; set; } = [new Plan { Id = 9, Codigo = "PRUEBA", Activo = true, MaxComprobantesMes = 100 }];

    public Task<IReadOnlyList<Plan>> ListarPlanesAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Planes);
    }

    public Task<Suscripcion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<(int Empresas, int Usuarios, int ComprobantesMes)> ConsumosAsync(int cuentaId, DateTime desdeUtc, DateTime hastaUtc, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<bool> UsuarioUsaCupoAsync(int cuentaId, int usuarioId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}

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
    public TokenAcceso Emitir(Usuario usuario, AccesoEmpresa empresa, Guid sesion, DateTime? reautenticadoEl = null)
    {
        UltimaEmpresa = empresa;
        UltimaSesion = sesion;
        UltimaReautenticacion = reautenticadoEl;

        return new TokenAcceso($"jwt:{usuario.IdPublico}:{empresa?.IdPublico}", reloj.GetUtcNow().UtcDateTime.AddMinutes(15));
    }

    /// <summary>Marca de reautenticación del último token emitido.</summary>
    public DateTime? UltimaReautenticacion { get; private set; }
}

/// <summary>
/// Repositorio en memoria con el mismo comportamiento que el de EF Core.
/// </summary>
internal sealed class RepositorioEnMemoria : IRepositorioUsuarios
{
    public Task RevocarSesionAsync(int usuarioId, Guid sesion, DateTime ahora, CancellationToken cancellationToken = default)
    {
        foreach (var token in Tokens.Where(x => x.UsuarioId == usuarioId && x.Sesion == sesion && x.RevocadoEl is null))
        {
            token.Revocar(ahora, MotivoRevocacion.CierreSesion);
        }

        return Task.CompletedTask;
    }

    public Task RecargarTokenAsync(TokenRefresco token, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<bool> ConsumirIntervaloTotpAsync(Usuario usuario, long intervalo, CancellationToken cancellationToken = default)
    {
        if (!usuario.Activo || !usuario.MfaHabilitado || usuario.SecretoTotpProtegido is null || usuario.UltimoIntervaloTotpAceptado >= intervalo)
        {
            return Task.FromResult(false);
        }

        usuario.UltimoIntervaloTotpAceptado = intervalo;
        return Task.FromResult(true);
    }
    public Task<T> EjecutarConBloqueoAsync<T>(Usuario usuario, Func<Task<T>> operacion, CancellationToken cancellationToken = default)
    {
        return operacion();
    }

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

    /// <inheritdoc />
    public Task<Usuario> ObtenerPorHashConfirmacionCorreoAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Usuarios.Find(u => u.HashTokenConfirmacionCorreo == hashToken));
    }

    /// <inheritdoc />
    public Task<Usuario> ObtenerPorHashRecuperacionClaveAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Usuarios.Find(u => u.HashTokenRecuperacionClave == hashToken));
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

    /// <inheritdoc />
    public Task<(bool TuvoSesiones, bool NavegadorConocido)> HistorialNavegadorAsync(int usuarioId, string navegador, CancellationToken cancellationToken = default)
    {
        var propias = Tokens.Where(t => t.UsuarioId == usuarioId).ToList();
        return Task.FromResult((propias.Count > 0, propias.Exists(t => t.Navegador == navegador)));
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

        return Task.FromResult(new PaginaEmpresas([.. lista.Skip(saltar).Take(top)], lista.Count));
    }

    /// <summary>Contraseñas anteriores guardadas.</summary>
    public List<ClaveAnterior> ClavesAnteriores { get; } = [];

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="cantidad">Cuántas.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash.</returns>
    public Task<IReadOnlyList<string>> ObtenerClavesAnterioresAsync(int usuarioId, int cantidad, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> hashes = [.. ClavesAnteriores.Where(c => c.UsuarioId == usuarioId).OrderByDescending(c => c.ReemplazadaEl).Take(cantidad).Select(c => c.PasswordHash)];
        return Task.FromResult(hashes);
    }

    /// <summary>Guarda la contraseña reemplazada y conserva solo las más recientes.</summary>
    /// <param name="clave">Contraseña reemplazada.</param>
    /// <param name="conservar">Cuántas se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea completada.</returns>
    public Task AgregarClaveAnteriorAsync(ClaveAnterior clave, int conservar, CancellationToken cancellationToken = default)
    {
        var sobrantes = ClavesAnteriores.Where(c => c.UsuarioId == clave.UsuarioId).OrderByDescending(c => c.ReemplazadaEl).Skip(Math.Max(conservar - 1, 0)).ToList();
        ClavesAnteriores.RemoveAll(sobrantes.Contains);
        ClavesAnteriores.Add(clave);
        return Task.CompletedTask;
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

/// <summary>Proveedor de correo controlable para pruebas de autenticación: guarda los mensajes enviados.</summary>
internal sealed class CorreoFalso : IServicioCorreo
{
    /// <inheritdoc />
    public bool Disponible { get; set; } = true;

    /// <summary>Mensajes enviados, en orden.</summary>
    public List<MensajeCorreo> Enviados { get; } = [];

    /// <summary>Último token de confirmación solicitado por el servicio.</summary>
    public string TokenConfirmacion => Enviados.OfType<CorreoConfirmacion>().LastOrDefault()?.Token;

    /// <summary>Último token de recuperación solicitado por el servicio.</summary>
    public string TokenRecuperacion => Enviados.OfType<CorreoRestablecimientoClave>().LastOrDefault()?.Token;

    /// <summary>Último código corto de recuperación enviado.</summary>
    public string CodigoRecuperacion => Enviados.OfType<CorreoCodigo>().LastOrDefault(c => c.Proposito == PropositoCodigoVerificacion.RecuperacionClave)?.Codigo;

    /// <summary>Último código para confirmar el correo.</summary>
    public string CodigoConfirmacion => Enviados.OfType<CorreoCodigo>().LastOrDefault(c => c.Proposito == PropositoCodigoVerificacion.ConfirmacionCorreo)?.Codigo;

    /// <inheritdoc />
    public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default)
    {
        Enviados.Add(mensaje);
        return Task.CompletedTask;
    }
}

/// <summary>Protector reversible y visible para pruebas: deja ver que el valor guardado no es el secreto original.</summary>
internal sealed class ProtectorFalso : IProtectorDatosSensibles
{
    private const string Prefijo = "protegido:";

    /// <inheritdoc />
    public string Proteger(string valor) => Prefijo + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(valor));

    /// <inheritdoc />
    public string Desproteger(string valorProtegido) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(valorProtegido[Prefijo.Length..]));
}

/// <summary>QR de mentira: las pruebas solo comprueban que se entrega una imagen.</summary>
internal sealed class QrFalso : IGeneradorQr
{
    /// <inheritdoc />
    public byte[] GenerarPng(string contenido) => [0x89, 0x50, 0x4E, 0x47];
}

/// <summary>Verificación por teléfono sin proveedor.</summary>
internal sealed class VerificacionFalsa : IServicioVerificacion
{
    /// <inheritdoc />
    public bool EstaDisponible(CanalVerificacion canal) => false;

    /// <inheritdoc />
    public Task<bool> EnviarCodigoAsync(string destino, CanalVerificacion canal, CancellationToken cancellationToken = default) => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> ComprobarCodigoAsync(string destino, string codigo, CancellationToken cancellationToken = default) => Task.FromResult(false);
}

/// <summary>Desafíos MFA, códigos de recuperación y de verificación en memoria.</summary>
internal sealed class SeguridadEnMemoria : IRepositorioSeguridadCuenta
{
    /// <summary>Desafíos creados.</summary>
    public List<DesafioMfa> Desafios { get; } = [];

    /// <summary>Hashes de códigos de recuperación MFA.</summary>
    public List<CodigoRecuperacionMfa> CodigosRecuperacion { get; } = [];

    /// <summary>Códigos de verificación enviados.</summary>
    public List<CodigoVerificacion> Codigos { get; } = [];

    /// <inheritdoc />
    public Task<DesafioMfa> ObtenerDesafioAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        Task.FromResult(Desafios.FirstOrDefault(x => x.IdPublico == idPublico));

    public Task<bool> ConsumirDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        if (desafio.ConsumidoEl is not null || desafio.Expira <= ahora || desafio.Intentos >= maxIntentos || !desafio.Usuario.Activo || !desafio.Usuario.MfaHabilitado || desafio.Usuario.BloqueadoHasta > ahora)
        {
            return Task.FromResult(false);
        }

        desafio.ConsumidoEl = ahora;
        return Task.FromResult(true);
    }

    public Task<bool> RegistrarFalloDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        if (desafio.ConsumidoEl is not null || desafio.Expira <= ahora || desafio.Intentos >= maxIntentos)
        {
            return Task.FromResult(false);
        }

        desafio.Intentos++;
        if (desafio.Intentos >= maxIntentos)
        {
            desafio.ConsumidoEl = ahora;
        }

        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task AgregarDesafioAsync(DesafioMfa desafio, DateTime ahora, CancellationToken cancellationToken = default)
    {
        Desafios.RemoveAll(x => x.UsuarioId == desafio.UsuarioId && (x.Expira <= ahora || x.ConsumidoEl != null));
        Desafios.Add(desafio);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task InvalidarDesafiosAsync(int usuarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        foreach (var desafio in Desafios.Where(x => x.UsuarioId == usuarioId && x.ConsumidoEl is null))
        {
            desafio.ConsumidoEl = ahora;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CodigoRecuperacionMfa>> ObtenerCodigosRecuperacionDisponiblesAsync(int usuarioId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CodigoRecuperacionMfa>>([.. CodigosRecuperacion.Where(x => x.UsuarioId == usuarioId && x.UsadoEl == null)]);

    public Task<bool> ConsumirCodigoRecuperacionAsync(int usuarioId, string hash, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var codigo = CodigosRecuperacion.SingleOrDefault(x => x.UsuarioId == usuarioId && x.HashCodigo == hash && x.UsadoEl is null);
        if (codigo is null)
        {
            return Task.FromResult(false);
        }

        codigo.UsadoEl = ahora;
        return Task.FromResult(true);
    }

    public async Task<bool> ConsumirCodigoYDesafioAsync(DesafioMfa desafio, string hash, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        if (!CodigosRecuperacion.Any(x => x.UsuarioId == desafio.UsuarioId && x.HashCodigo == hash && x.UsadoEl is null))
        {
            return false;
        }

        return await ConsumirDesafioAsync(desafio, ahora, maxIntentos, cancellationToken)
            && await ConsumirCodigoRecuperacionAsync(desafio.UsuarioId, hash, ahora, cancellationToken);
    }

    /// <inheritdoc />
    public Task ReemplazarCodigosRecuperacionAsync(int usuarioId, IEnumerable<string> hashes, CancellationToken cancellationToken = default)
    {
        CodigosRecuperacion.RemoveAll(x => x.UsuarioId == usuarioId);
        CodigosRecuperacion.AddRange(hashes.Select(h => new CodigoRecuperacionMfa { UsuarioId = usuarioId, HashCodigo = h }));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task EliminarCodigosRecuperacionAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        CodigosRecuperacion.RemoveAll(x => x.UsuarioId == usuarioId);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<CodigoVerificacion> ObtenerCodigoVigenteAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default) =>
        Task.FromResult(Codigos.Where(x => x.UsuarioId == usuarioId && x.Proposito == proposito && x.ConsumidoEl == null && x.Expira > ahora)
            .OrderByDescending(x => x.CreadoEl).FirstOrDefault());

    /// <inheritdoc />
    public Task InvalidarCodigosAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default)
    {
        foreach (var codigo in Codigos.Where(x => x.UsuarioId == usuarioId && x.Proposito == proposito && x.ConsumidoEl == null))
        {
            codigo.ConsumidoEl = ahora;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void AgregarCodigo(CodigoVerificacion codigo) => Codigos.Add(codigo);
}

/// <summary>Auditoría en memoria.</summary>
internal sealed class AuditoriaEnMemoria : IRegistroAuditoria
{
    /// <summary>Registros guardados.</summary>
    public List<Auditoria> Registros { get; } = [];

    /// <inheritdoc />
    public Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        Registros.Add(auditoria);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Auditoria>>([.. Registros.Where(a => a.UsuarioId == usuarioId && a.Accion.StartsWith(prefijo, StringComparison.Ordinal))
            .OrderByDescending(a => a.Fecha).Take(top)]);
    }

    /// <inheritdoc />
    public Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Registros.Exists(a => a.EmpresaId == empresaId && a.Accion == accion && a.Fecha >= desde));
    }
}

/// <summary>Cliente fijo (IP y navegador) para las pruebas.</summary>
internal sealed class ClienteFalso : IClienteActual
{
    /// <inheritdoc />
    public string Ip { get; set; } = "127.0.0.1";

    /// <inheritdoc />
    public string Navegador { get; set; } = "Mozilla/5.0 (Windows NT 10.0) Chrome/130.0";
}

/// <summary>Proveedor de verificación por teléfono simulado: con <see cref="Habilitado"/> acepta el código "246810".</summary>
internal sealed class VerificacionSimulada : IServicioVerificacion
{
    /// <summary>Código que acepta el proveedor simulado.</summary>
    public const string CodigoValido = "246810";

    /// <summary>Si hay proveedor.</summary>
    public bool Habilitado { get; set; }

    /// <summary>Destinos a los que se envió un código.</summary>
    public List<(string Destino, CanalVerificacion Canal)> Envios { get; } = [];

    /// <inheritdoc />
    public bool EstaDisponible(CanalVerificacion canal) => Habilitado && canal != CanalVerificacion.WhatsApp;

    /// <inheritdoc />
    public Task<bool> EnviarCodigoAsync(string destino, CanalVerificacion canal, CancellationToken cancellationToken = default)
    {
        Envios.Add((destino, canal));
        return Task.FromResult(Habilitado);
    }

    /// <inheritdoc />
    public Task<bool> ComprobarCodigoAsync(string destino, string codigo, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Habilitado && Envios.Exists(e => e.Destino == destino) && codigo == CodigoValido);
    }
}

/// <summary>Arma los servicios de autenticación con dobles, para no repetir sus dependencias en cada prueba.</summary>
internal static class Fabrica
{
    /// <summary>Avisos de seguridad sobre una auditoría y un correo en memoria.</summary>
    public static AvisosSeguridad Avisos(IRegistroAuditoria auditoria, IServicioCorreo correo)
    {
        return new AvisosSeguridad(auditoria, correo, new ClienteFalso(), NullLogger<AvisosSeguridad>.Instance);
    }

    /// <summary>Servicio de autenticación con dobles.</summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    public static AutenticacionService Autenticacion(
        RepositorioEnMemoria repo,
        IEmisorTokens emisor,
        CorreoFalso correo,
        SeguridadEnMemoria seguridad,
        OpcionesCorreo opcionesCorreo,
        OpcionesMfa opcionesMfa,
        OpcionesSeguridadCuenta seguridadCuenta,
        OpcionesSesion opcionesSesion,
        TimeProvider reloj,
        IRegistroAuditoria auditoria = null,
        IServicioVerificacion verificacion = null,
        OpcionesPrueba opcionesPrueba = null,
        IRepositorioSuscripciones planes = null)
    {
        return new AutenticacionService(repo, new HasherFalso(), emisor, correo, Avisos(auditoria ?? new AuditoriaEnMemoria(), correo),
            verificacion ?? new VerificacionFalsa(), seguridad, new ProtectorFalso(), opcionesCorreo, opcionesMfa, seguridadCuenta,
            opcionesSesion, opcionesPrueba ?? new OpcionesPrueba { CodigoPlan = "PRUEBA", DuracionDias = 30 }, planes ?? new PlanesPruebaEnMemoria(), new HistorialClaves(repo, new HasherFalso()), reloj, NullLogger<AutenticacionService>.Instance);
    }

    /// <summary>Servicio de seguridad de la cuenta con dobles.</summary>
    public static SeguridadCuentaService SeguridadCuenta(
        RepositorioEnMemoria repo,
        SeguridadEnMemoria seguridad,
        CorreoFalso correo,
        OpcionesMfa opcionesMfa,
        TimeProvider reloj,
        IRegistroAuditoria auditoria = null,
        IServicioVerificacion verificacion = null)
    {
        var registro = auditoria ?? new AuditoriaEnMemoria();
        return new SeguridadCuentaService(repo, seguridad, new HasherFalso(), new ProtectorFalso(), correo, verificacion ?? new VerificacionFalsa(),
            new QrFalso(), Avisos(registro, correo), registro, opcionesMfa, reloj, NullLogger<SeguridadCuentaService>.Instance);
    }
}