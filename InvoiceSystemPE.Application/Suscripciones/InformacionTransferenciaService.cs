using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Expone únicamente al titular los destinos configurados para transferencias.</summary>
public sealed class InformacionTransferenciaService(IRepositorioEmpresas empresas, IRepositorioDestinosTransferencia destinos, OpcionesTransferencia opciones, IAnalizadorArchivos analizador) : IInformacionTransferenciaService
{
    /// <summary>Consulta destinos sin registrar ni aprobar pagos.</summary>
    public async Task<ApiResponse<InformacionTransferencia>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return ApiResponse<InformacionTransferencia>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden027, AppResponseCodes.Messages.BusinessErrors.Forbidden027);
        }

        var cuentas = (await destinos.ListarAsync(false, cancellationToken)).Select(x => new CuentaDestinoTransferencia
        {
            IdPublico = x.IdPublico,
            CodigoEntidad = x.EntidadFinanciera?.Codigo,
            Entidad = x.Entidad,
            Titular = x.Titular,
            Moneda = x.Moneda,
            NumeroCuenta = x.NumeroCuenta,
            Cci = x.Cci
        }).Where(Valida).ToList();
        var configurada = opciones.Habilitado && opciones.MaxBytesVoucher > 0 && opciones.MaxBytesSolicitudVoucher > opciones.MaxBytesVoucher && cuentas.Count > 0 && analizador.EstaConfigurado();

        return ApiResponse<InformacionTransferencia>.Ok(new InformacionTransferencia(configurada, configurada ? opciones.MaxBytesVoucher : 0, configurada ? cuentas : []), AppResponseMessages.EndpointOperations.SuscripcionConsultarTransferencia, AppResponseCodes.Messages.EndpointOperations.SuscripcionConsultarTransferencia);
    }

    internal static bool Valida(CuentaDestinoTransferencia cuenta)
    {
        return cuenta is not null && TextoValido(cuenta.Entidad, 150) && TextoValido(cuenta.Titular, 200)
            && cuenta.Moneda?.Trim().Equals("PEN", StringComparison.OrdinalIgnoreCase) == true
            && NumeroValido(cuenta.NumeroCuenta, 34) && (string.IsNullOrWhiteSpace(cuenta.Cci) || NumeroValido(cuenta.Cci, 34));
    }

    private static bool TextoValido(string valor, int maximo)
    {
        return !string.IsNullOrWhiteSpace(valor) && valor.Trim().Length <= maximo && !valor.Any(char.IsControl);
    }

    private static bool NumeroValido(string valor, int maximo)
    {
        return !string.IsNullOrWhiteSpace(valor) && valor.Trim().Length <= maximo && valor.Trim().All(char.IsAsciiDigit);
    }
}