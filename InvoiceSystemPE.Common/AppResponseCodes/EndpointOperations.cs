namespace InvoiceSystemPE.Common;

public static partial class AppResponseCodes
{
    public static partial class Messages
    {
        /// <summary>Mensajes de las operaciones HTTP.</summary>
        public static class EndpointOperations
        {
            /// <summary>Identificador del reporte de telemetría recibido.</summary>
            public const string TelemetryReceived = "EndpointOperations.TelemetryReceived";

            /// <summary>Mensaje PlataformaPanelConsultarEliminacionTarjeta.</summary>
            public const string PlataformaPanelConsultarEliminacionTarjeta = "EndpointOperations.PlataformaPanelConsultarEliminacionTarjeta";

            /// <summary>Mensaje PlataformaPanelConciliarTarjeta.</summary>
            public const string PlataformaPanelConciliarTarjeta = "EndpointOperations.PlataformaPanelConciliarTarjeta";

            /// <summary>Mensaje PlataformaPanelListarTarjetasPendientes.</summary>
            public const string PlataformaPanelListarTarjetasPendientes = "EndpointOperations.PlataformaPanelListarTarjetasPendientes";

            /// <summary>Mensaje PlataformaPanelConciliar.</summary>
            public const string PlataformaPanelConciliar = "EndpointOperations.PlataformaPanelConciliar";

            /// <summary>Mensaje PlataformaPanelCerrarIntento.</summary>
            public const string PlataformaPanelCerrarIntento = "EndpointOperations.PlataformaPanelCerrarIntento";

            /// <summary>Mensaje PlataformaPanelListarIntentosPendientes.</summary>
            public const string PlataformaPanelListarIntentosPendientes = "EndpointOperations.PlataformaPanelListarIntentosPendientes";

            /// <summary>Mensaje PlataformaPanelRevisarIncidencia.</summary>
            public const string PlataformaPanelRevisarIncidencia = "EndpointOperations.PlataformaPanelRevisarIncidencia";

            /// <summary>Mensaje PlataformaPanelListarIncidencias.</summary>
            public const string PlataformaPanelListarIncidencias = "EndpointOperations.PlataformaPanelListarIncidencias";

            /// <summary>Mensaje PlataformaPanelObtener.</summary>
            public const string PlataformaPanelObtener = "EndpointOperations.PlataformaPanelObtener";

            /// <summary>Mensaje PlataformaPanelListarPagosCuenta.</summary>
            public const string PlataformaPanelListarPagosCuenta = "EndpointOperations.PlataformaPanelListarPagosCuenta";

            /// <summary>Mensaje PlataformaPanelListarPeriodosCuenta.</summary>
            public const string PlataformaPanelListarPeriodosCuenta = "EndpointOperations.PlataformaPanelListarPeriodosCuenta";

            /// <summary>Mensaje PlataformaPanelListarCuentas.</summary>
            public const string PlataformaPanelListarCuentas = "EndpointOperations.PlataformaPanelListarCuentas";

            /// <summary>Mensaje ComprobantesCompartidosObtener.</summary>
            public const string ComprobantesCompartidosObtener = "EndpointOperations.ComprobantesCompartidosObtener";

            /// <summary>Mensaje HealthGet.</summary>
            public const string HealthGet = "EndpointOperations.HealthGet";

            /// <summary>Mensaje HealthReadyGet.</summary>
            public const string HealthReadyGet = "EndpointOperations.HealthReadyGet";

            /// <summary>Mensaje HealthExternalGet.</summary>
            public const string HealthExternalGet = "EndpointOperations.HealthExternalGet";


            /// <summary>Mensaje SeguridadListarPermisos.</summary>
            public const string SeguridadListarPermisos = "EndpointOperations.SeguridadListarPermisos";

            /// <summary>Mensaje SeguridadListarPerfiles.</summary>
            public const string SeguridadListarPerfiles = "EndpointOperations.SeguridadListarPerfiles";

            /// <summary>Mensaje SeguridadCrearPerfil.</summary>
            public const string SeguridadCrearPerfil = "EndpointOperations.SeguridadCrearPerfil";

            /// <summary>Mensaje SeguridadActualizarPerfil.</summary>
            public const string SeguridadActualizarPerfil = "EndpointOperations.SeguridadActualizarPerfil";

            /// <summary>Mensaje SeguridadEliminarPerfil.</summary>
            public const string SeguridadEliminarPerfil = "EndpointOperations.SeguridadEliminarPerfil";

            /// <summary>Mensaje SeguridadListarUsuarios.</summary>
            public const string SeguridadListarUsuarios = "EndpointOperations.SeguridadListarUsuarios";

            /// <summary>Mensaje SeguridadAgregarUsuario.</summary>
            public const string SeguridadAgregarUsuario = "EndpointOperations.SeguridadAgregarUsuario";

            /// <summary>Mensaje SeguridadActualizarAcceso.</summary>
            public const string SeguridadActualizarAcceso = "EndpointOperations.SeguridadActualizarAcceso";

            /// <summary>Mensaje SeguridadQuitarAcceso.</summary>
            public const string SeguridadQuitarAcceso = "EndpointOperations.SeguridadQuitarAcceso";

            /// <summary>Mensaje SeguridadRestablecerAcceso.</summary>
            public const string SeguridadRestablecerAcceso = "EndpointOperations.SeguridadRestablecerAcceso";

            /// <summary>Mensaje SeguridadCuentaEstado.</summary>
            public const string SeguridadCuentaEstado = "EndpointOperations.SeguridadCuentaEstado";

            /// <summary>Mensaje SeguridadCuentaIniciarMfa.</summary>
            public const string SeguridadCuentaIniciarMfa = "EndpointOperations.SeguridadCuentaIniciarMfa";

            /// <summary>Mensaje SeguridadCuentaConfirmarMfa.</summary>
            public const string SeguridadCuentaConfirmarMfa = "EndpointOperations.SeguridadCuentaConfirmarMfa";

            /// <summary>Mensaje SeguridadCuentaRegenerarCodigos.</summary>
            public const string SeguridadCuentaRegenerarCodigos = "EndpointOperations.SeguridadCuentaRegenerarCodigos";

            /// <summary>Mensaje SeguridadCuentaDesactivarMfa.</summary>
            public const string SeguridadCuentaDesactivarMfa = "EndpointOperations.SeguridadCuentaDesactivarMfa";

            /// <summary>Mensaje SeguridadCuentaEnviarCodigoTelefono.</summary>
            public const string SeguridadCuentaEnviarCodigoTelefono = "EndpointOperations.SeguridadCuentaEnviarCodigoTelefono";

            /// <summary>Mensaje SeguridadCuentaVerificarTelefono.</summary>
            public const string SeguridadCuentaVerificarTelefono = "EndpointOperations.SeguridadCuentaVerificarTelefono";

            /// <summary>Mensaje SeguridadCuentaActividad.</summary>
            public const string SeguridadCuentaActividad = "EndpointOperations.SeguridadCuentaActividad";

            /// <summary>Mensaje SeguridadCuentaReautenticar.</summary>
            public const string SeguridadCuentaReautenticar = "EndpointOperations.SeguridadCuentaReautenticar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoRegistrar.</summary>
            public const string SolicitudesPlanPersonalizadoRegistrar = "EndpointOperations.SolicitudesPlanPersonalizadoRegistrar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoRetirar.</summary>
            public const string SolicitudesPlanPersonalizadoRetirar = "EndpointOperations.SolicitudesPlanPersonalizadoRetirar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoObtenerPropuesta.</summary>
            public const string SolicitudesPlanPersonalizadoObtenerPropuesta = "EndpointOperations.SolicitudesPlanPersonalizadoObtenerPropuesta";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoHistorial.</summary>
            public const string SolicitudesPlanPersonalizadoHistorial = "EndpointOperations.SolicitudesPlanPersonalizadoHistorial";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCotizarInmediata.</summary>
            public const string SolicitudesPlanPersonalizadoCotizarInmediata = "EndpointOperations.SolicitudesPlanPersonalizadoCotizarInmediata";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoAceptar.</summary>
            public const string SolicitudesPlanPersonalizadoAceptar = "EndpointOperations.SolicitudesPlanPersonalizadoAceptar";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrden.</summary>
            public const string SolicitudesPlanPersonalizadoCrearOrden = "EndpointOperations.SolicitudesPlanPersonalizadoCrearOrden";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrdenInmediata.</summary>
            public const string SolicitudesPlanPersonalizadoCrearOrdenInmediata = "EndpointOperations.SolicitudesPlanPersonalizadoCrearOrdenInmediata";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoAplicarGratuita.</summary>
            public const string SolicitudesPlanPersonalizadoAplicarGratuita = "EndpointOperations.SolicitudesPlanPersonalizadoAplicarGratuita";

            /// <summary>Mensaje SolicitudesPlanPersonalizadoListar.</summary>
            public const string SolicitudesPlanPersonalizadoListar = "EndpointOperations.SolicitudesPlanPersonalizadoListar";

            /// <summary>Mensaje SuscripcionConsultarMediosPago.</summary>
            public const string SuscripcionConsultarMediosPago = "EndpointOperations.SuscripcionConsultarMediosPago";

            /// <summary>Mensaje SuscripcionConsultarTransferencia.</summary>
            public const string SuscripcionConsultarTransferencia = "EndpointOperations.SuscripcionConsultarTransferencia";

            /// <summary>Mensaje SuscripcionListarPlanes.</summary>
            public const string SuscripcionListarPlanes = "EndpointOperations.SuscripcionListarPlanes";

            /// <summary>Mensaje SuscripcionObtener.</summary>
            public const string SuscripcionObtener = "EndpointOperations.SuscripcionObtener";

            /// <summary>Mensaje SuscripcionCotizar.</summary>
            public const string SuscripcionCotizar = "EndpointOperations.SuscripcionCotizar";

            /// <summary>Mensaje SuscripcionCotizarCupon.</summary>
            public const string SuscripcionCotizarCupon = "EndpointOperations.SuscripcionCotizarCupon";

            /// <summary>Mensaje SuscripcionCotizarCambio.</summary>
            public const string SuscripcionCotizarCambio = "EndpointOperations.SuscripcionCotizarCambio";

            /// <summary>Mensaje SuscripcionCrearOrden.</summary>
            public const string SuscripcionCrearOrden = "EndpointOperations.SuscripcionCrearOrden";

            /// <summary>Mensaje SuscripcionCrearOrdenConCupon.</summary>
            public const string SuscripcionCrearOrdenConCupon = "EndpointOperations.SuscripcionCrearOrdenConCupon";

            /// <summary>Mensaje SuscripcionAplicarCuponSinCobro.</summary>
            public const string SuscripcionAplicarCuponSinCobro = "EndpointOperations.SuscripcionAplicarCuponSinCobro";

            /// <summary>Mensaje SuscripcionLiberarCupon.</summary>
            public const string SuscripcionLiberarCupon = "EndpointOperations.SuscripcionLiberarCupon";

            /// <summary>Mensaje SuscripcionCrearOrdenCambio.</summary>
            public const string SuscripcionCrearOrdenCambio = "EndpointOperations.SuscripcionCrearOrdenCambio";

            /// <summary>Mensaje SuscripcionAceptarOrdenCambio.</summary>
            public const string SuscripcionAceptarOrdenCambio = "EndpointOperations.SuscripcionAceptarOrdenCambio";

            /// <summary>Mensaje SuscripcionAplicarCambioSinCobro.</summary>
            public const string SuscripcionAplicarCambioSinCobro = "EndpointOperations.SuscripcionAplicarCambioSinCobro";

            /// <summary>Mensaje SuscripcionListarOrdenes.</summary>
            public const string SuscripcionListarOrdenes = "EndpointOperations.SuscripcionListarOrdenes";

            /// <summary>Mensaje SuscripcionPrepararCheckout.</summary>
            public const string SuscripcionPrepararCheckout = "EndpointOperations.SuscripcionPrepararCheckout";

            /// <summary>Mensaje SuscripcionObtenerCheckout.</summary>
            public const string SuscripcionObtenerCheckout = "EndpointOperations.SuscripcionObtenerCheckout";

            /// <summary>Mensaje SuscripcionVerificarPago.</summary>
            public const string SuscripcionVerificarPago = "EndpointOperations.SuscripcionVerificarPago";

            /// <summary>Mensaje SuscripcionConciliarPago.</summary>
            public const string SuscripcionConciliarPago = "EndpointOperations.SuscripcionConciliarPago";

            /// <summary>Mensaje SuscripcionCrearCargo.</summary>
            public const string SuscripcionCrearCargo = "EndpointOperations.SuscripcionCrearCargo";

            /// <summary>Mensaje SuscripcionPrepararSesionIzipay.</summary>
            public const string SuscripcionPrepararSesionIzipay = "EndpointOperations.SuscripcionPrepararSesionIzipay";

            /// <summary>Mensaje SuscripcionConsultarIzipay.</summary>
            public const string SuscripcionConsultarIzipay = "EndpointOperations.SuscripcionConsultarIzipay";

            /// <summary>Mensaje SuscripcionContinuarCargo.</summary>
            public const string SuscripcionContinuarCargo = "EndpointOperations.SuscripcionContinuarCargo";

            /// <summary>Mensaje SuscripcionConsultarCargo.</summary>
            public const string SuscripcionConsultarCargo = "EndpointOperations.SuscripcionConsultarCargo";

            /// <summary>Mensaje SuscripcionRegistrarVoucher.</summary>
            public const string SuscripcionRegistrarVoucher = "EndpointOperations.SuscripcionRegistrarVoucher";

            /// <summary>Mensaje SuscripcionObtenerVoucher.</summary>
            public const string SuscripcionObtenerVoucher = "EndpointOperations.SuscripcionObtenerVoucher";

            /// <summary>Mensaje TarjetasPagoCondiciones.</summary>
            public const string TarjetasPagoCondiciones = "EndpointOperations.TarjetasPagoCondiciones";

            /// <summary>Mensaje TarjetasPagoListar.</summary>
            public const string TarjetasPagoListar = "EndpointOperations.TarjetasPagoListar";

            /// <summary>Mensaje TarjetasPagoRegistrar.</summary>
            public const string TarjetasPagoRegistrar = "EndpointOperations.TarjetasPagoRegistrar";

            /// <summary>Mensaje TarjetasPagoAceptacion.</summary>
            public const string TarjetasPagoAceptacion = "EndpointOperations.TarjetasPagoAceptacion";

            /// <summary>Mensaje TarjetasPagoDeshabilitar.</summary>
            public const string TarjetasPagoDeshabilitar = "EndpointOperations.TarjetasPagoDeshabilitar";

            /// <summary>Mensaje TarjetasPagoEliminarEnProveedor.</summary>
            public const string TarjetasPagoEliminarEnProveedor = "EndpointOperations.TarjetasPagoEliminarEnProveedor";


            /// <summary>Mensaje ApiKeysListar.</summary>
            public const string ApiKeysListar = "EndpointOperations.ApiKeysListar";

            /// <summary>Mensaje ApiKeysCrear.</summary>
            public const string ApiKeysCrear = "EndpointOperations.ApiKeysCrear";

            /// <summary>Mensaje ApiKeysRevocar.</summary>
            public const string ApiKeysRevocar = "EndpointOperations.ApiKeysRevocar";

            /// <summary>Mensaje AuditoriaEmpresaListar.</summary>
            public const string AuditoriaEmpresaListar = "EndpointOperations.AuditoriaEmpresaListar";

            /// <summary>Mensaje CatalogoProductosBuscarProductos.</summary>
            public const string CatalogoProductosBuscarProductos = "EndpointOperations.CatalogoProductosBuscarProductos";

            /// <summary>Mensaje CatalogoProductosValidarProducto.</summary>
            public const string CatalogoProductosValidarProducto = "EndpointOperations.CatalogoProductosValidarProducto";

            /// <summary>Mensaje CatalogosObtener.</summary>
            public const string CatalogosObtener = "EndpointOperations.CatalogosObtener";

            /// <summary>Mensaje CatalogoUbigeosBuscarUbigeos.</summary>
            public const string CatalogoUbigeosBuscarUbigeos = "EndpointOperations.CatalogoUbigeosBuscarUbigeos";

            /// <summary>Mensaje CredencialesEmpresaObtener.</summary>
            public const string CredencialesEmpresaObtener = "EndpointOperations.CredencialesEmpresaObtener";

            /// <summary>Mensaje CredencialesEmpresaGuardar.</summary>
            public const string CredencialesEmpresaGuardar = "EndpointOperations.CredencialesEmpresaGuardar";

            /// <summary>Mensaje LotesListar.</summary>
            public const string LotesListar = "EndpointOperations.LotesListar";

            /// <summary>Mensaje LotesObtener.</summary>
            public const string LotesObtener = "EndpointOperations.LotesObtener";

            /// <summary>Mensaje MiPerfilObtener.</summary>
            public const string MiPerfilObtener = "EndpointOperations.MiPerfilObtener";

            /// <summary>Mensaje MiPerfilActualizar.</summary>
            public const string MiPerfilActualizar = "EndpointOperations.MiPerfilActualizar";

            /// <summary>Mensaje PanelObtenerEmpresa.</summary>
            public const string PanelObtenerEmpresa = "EndpointOperations.PanelObtenerEmpresa";

            /// <summary>Mensaje PanelObtenerMultiempresa.</summary>
            public const string PanelObtenerMultiempresa = "EndpointOperations.PanelObtenerMultiempresa";

            /// <summary>Mensaje PanelObtenerVentas.</summary>
            public const string PanelObtenerVentas = "EndpointOperations.PanelObtenerVentas";

            /// <summary>Mensaje PlataformaAccesoListar.</summary>
            public const string PlataformaAccesoListar = "EndpointOperations.PlataformaAccesoListar";

            /// <summary>Mensaje PlataformaAuditoriaAuditoria.</summary>
            public const string PlataformaAuditoriaAuditoria = "EndpointOperations.PlataformaAuditoriaAuditoria";

            /// <summary>Mensaje PlataformaAuditoriaEventosTecnicos.</summary>
            public const string PlataformaAuditoriaEventosTecnicos = "EndpointOperations.PlataformaAuditoriaEventosTecnicos";

            /// <summary>Mensaje PlataformaCuponesListar.</summary>
            public const string PlataformaCuponesListar = "EndpointOperations.PlataformaCuponesListar";

            /// <summary>Mensaje PlataformaCuponesCrear.</summary>
            public const string PlataformaCuponesCrear = "EndpointOperations.PlataformaCuponesCrear";

            /// <summary>Mensaje PlataformaCuponesDesactivar.</summary>
            public const string PlataformaCuponesDesactivar = "EndpointOperations.PlataformaCuponesDesactivar";

            /// <summary>Mensaje PlataformaDestinosTransferenciaListar.</summary>
            public const string PlataformaDestinosTransferenciaListar = "EndpointOperations.PlataformaDestinosTransferenciaListar";

            /// <summary>Mensaje PlataformaDestinosTransferenciaCrear.</summary>
            public const string PlataformaDestinosTransferenciaCrear = "EndpointOperations.PlataformaDestinosTransferenciaCrear";

            /// <summary>Mensaje PlataformaDestinosTransferenciaDesactivar.</summary>
            public const string PlataformaDestinosTransferenciaDesactivar = "EndpointOperations.PlataformaDestinosTransferenciaDesactivar";

            /// <summary>Mensaje PlataformaEntidadesFinancierasListar.</summary>
            public const string PlataformaEntidadesFinancierasListar = "EndpointOperations.PlataformaEntidadesFinancierasListar";

            /// <summary>Mensaje PlataformaEntidadesFinancierasCrear.</summary>
            public const string PlataformaEntidadesFinancierasCrear = "EndpointOperations.PlataformaEntidadesFinancierasCrear";

            /// <summary>Mensaje PlataformaEntidadesFinancierasActualizar.</summary>
            public const string PlataformaEntidadesFinancierasActualizar = "EndpointOperations.PlataformaEntidadesFinancierasActualizar";

            /// <summary>Mensaje PlataformaPermisosListar.</summary>
            public const string PlataformaPermisosListar = "EndpointOperations.PlataformaPermisosListar";

            /// <summary>Mensaje PlataformaPermisosCambiar.</summary>
            public const string PlataformaPermisosCambiar = "EndpointOperations.PlataformaPermisosCambiar";

            /// <summary>Mensaje PlataformaPlanesListar.</summary>
            public const string PlataformaPlanesListar = "EndpointOperations.PlataformaPlanesListar";

            /// <summary>Mensaje PlataformaPlanesActualizar.</summary>
            public const string PlataformaPlanesActualizar = "EndpointOperations.PlataformaPlanesActualizar";

            /// <summary>Mensaje PlataformaPlanesActualizarBeneficios.</summary>
            public const string PlataformaPlanesActualizarBeneficios = "EndpointOperations.PlataformaPlanesActualizarBeneficios";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoCerrar.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoCerrar = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoCerrar";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoProponer.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoProponer = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoProponer";

            /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoListar.</summary>
            public const string PlataformaSolicitudesPlanPersonalizadoListar = "EndpointOperations.PlataformaSolicitudesPlanPersonalizadoListar";

            /// <summary>Mensaje PlataformaVouchersListar.</summary>
            public const string PlataformaVouchersListar = "EndpointOperations.PlataformaVouchersListar";

            /// <summary>Mensaje PlataformaVouchersListarResueltos.</summary>
            public const string PlataformaVouchersListarResueltos = "EndpointOperations.PlataformaVouchersListarResueltos";

            /// <summary>Mensaje PlataformaVouchersResolver.</summary>
            public const string PlataformaVouchersResolver = "EndpointOperations.PlataformaVouchersResolver";

            /// <summary>Mensaje RenovacionAutorizacionCondiciones.</summary>
            public const string RenovacionAutorizacionCondiciones = "EndpointOperations.RenovacionAutorizacionCondiciones";

            /// <summary>Mensaje RenovacionAutorizacionProyectar.</summary>
            public const string RenovacionAutorizacionProyectar = "EndpointOperations.RenovacionAutorizacionProyectar";

            /// <summary>Mensaje RenovacionAutorizacionObtener.</summary>
            public const string RenovacionAutorizacionObtener = "EndpointOperations.RenovacionAutorizacionObtener";

            /// <summary>Mensaje RenovacionAutorizacionAutorizar.</summary>
            public const string RenovacionAutorizacionAutorizar = "EndpointOperations.RenovacionAutorizacionAutorizar";

            /// <summary>Mensaje RenovacionAutorizacionRevocar.</summary>
            public const string RenovacionAutorizacionRevocar = "EndpointOperations.RenovacionAutorizacionRevocar";

            /// <summary>Código de PlataformaPermisosBuscar.</summary>
            public const string PlataformaPermisosBuscar = "EndpointOperations.PlataformaPermisosBuscar";

            /// <summary>Código de PlataformaPermisosListarAsignados.</summary>
            public const string PlataformaPermisosListarAsignados = "EndpointOperations.PlataformaPermisosListarAsignados";

            /// <summary>Código de PlataformaPanelRehabilitarPeriodos.</summary>
            public const string PlataformaPanelRehabilitarPeriodos = "EndpointOperations.PlataformaPanelRehabilitarPeriodos";

            /// <summary>Código de PlataformaPanelTendencias.</summary>
            public const string PlataformaPanelTendencias = "EndpointOperations.PlataformaPanelTendencias";
        }
    }
}