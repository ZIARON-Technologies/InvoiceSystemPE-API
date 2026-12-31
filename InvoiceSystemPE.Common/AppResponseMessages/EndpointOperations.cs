namespace InvoiceSystemPE.Common;

public static partial class AppResponseMessages
{
    /// <summary>Mensajes de las operaciones HTTP.</summary>
    public static class EndpointOperations
    {
        /// <summary>Reporte de telemetría recibido.</summary>
        public const string TelemetryReceived = "Reporte recibido correctamente.";

        /// <summary>Mensaje PlataformaPanelConsultarEliminacionTarjeta.</summary>
        public const string PlataformaPanelConsultarEliminacionTarjeta = "Consulta de eliminación de tarjeta procesada.";

        /// <summary>Mensaje PlataformaPanelConciliarTarjeta.</summary>
        public const string PlataformaPanelConciliarTarjeta = "Conciliación de tarjeta procesada.";

        /// <summary>Mensaje PlataformaPanelListarTarjetasPendientes.</summary>
        public const string PlataformaPanelListarTarjetasPendientes = "Tarjetas pendientes consultadas correctamente.";

        /// <summary>Mensaje PlataformaPanelConciliar.</summary>
        public const string PlataformaPanelConciliar = "Conciliación administrativa procesada.";

        /// <summary>Mensaje PlataformaPanelCerrarIntento.</summary>
        public const string PlataformaPanelCerrarIntento = "Cierre de intento procesado.";

        /// <summary>Mensaje PlataformaPanelListarIntentosPendientes.</summary>
        public const string PlataformaPanelListarIntentosPendientes = "Intentos pendientes consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelRevisarIncidencia.</summary>
        public const string PlataformaPanelRevisarIncidencia = "Revisión de incidencia procesada.";

        /// <summary>Mensaje PlataformaPanelListarIncidencias.</summary>
        public const string PlataformaPanelListarIncidencias = "Incidencias consultadas correctamente.";

        /// <summary>Mensaje PlataformaPanelObtener.</summary>
        public const string PlataformaPanelObtener = "Indicadores de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarPagosCuenta.</summary>
        public const string PlataformaPanelListarPagosCuenta = "Pagos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarPeriodosCuenta.</summary>
        public const string PlataformaPanelListarPeriodosCuenta = "Períodos de la cuenta consultados correctamente.";

        /// <summary>Mensaje PlataformaPanelListarCuentas.</summary>
        public const string PlataformaPanelListarCuentas = "Cuentas consultadas correctamente.";

        /// <summary>Mensaje ComprobantesCompartidosObtener.</summary>
        public const string ComprobantesCompartidosObtener = "Comprobante compartido consultado correctamente.";

        /// <summary>Mensaje HealthGet.</summary>
        public const string HealthGet = "Estado del servicio consultado correctamente.";

        /// <summary>Mensaje HealthReadyGet.</summary>
        public const string HealthReadyGet = "El servicio y sus dependencias están listos.";

        /// <summary>Mensaje HealthExternalGet.</summary>
        public const string HealthExternalGet = "Estado de los servicios externos consultado correctamente.";


        /// <summary>Mensaje SeguridadListarPermisos.</summary>
        public const string SeguridadListarPermisos = "Permisos consultados correctamente.";

        /// <summary>Mensaje SeguridadListarPerfiles.</summary>
        public const string SeguridadListarPerfiles = "Perfiles consultados correctamente.";

        /// <summary>Mensaje SeguridadCrearPerfil.</summary>
        public const string SeguridadCrearPerfil = "Perfil registrado correctamente.";

        /// <summary>Mensaje SeguridadActualizarPerfil.</summary>
        public const string SeguridadActualizarPerfil = "Perfil actualizado correctamente.";

        /// <summary>Mensaje SeguridadEliminarPerfil.</summary>
        public const string SeguridadEliminarPerfil = "Eliminación del perfil procesada.";

        /// <summary>Mensaje SeguridadListarUsuarios.</summary>
        public const string SeguridadListarUsuarios = "Usuarios consultados correctamente.";

        /// <summary>Mensaje SeguridadAgregarUsuario.</summary>
        public const string SeguridadAgregarUsuario = "Acceso del usuario procesado.";

        /// <summary>Mensaje SeguridadActualizarAcceso.</summary>
        public const string SeguridadActualizarAcceso = "Acceso del usuario actualizado correctamente.";

        /// <summary>Mensaje SeguridadQuitarAcceso.</summary>
        public const string SeguridadQuitarAcceso = "Retiro de acceso del usuario procesado.";

        /// <summary>Mensaje SeguridadRestablecerAcceso.</summary>
        public const string SeguridadRestablecerAcceso = "Solicitud de restablecimiento de acceso procesada.";

        /// <summary>Mensaje SeguridadCuentaEstado.</summary>
        public const string SeguridadCuentaEstado = "Estado de seguridad consultado correctamente.";

        /// <summary>Mensaje SeguridadCuentaIniciarMfa.</summary>
        public const string SeguridadCuentaIniciarMfa = "Configuración de verificación en dos pasos iniciada.";

        /// <summary>Mensaje SeguridadCuentaConfirmarMfa.</summary>
        public const string SeguridadCuentaConfirmarMfa = "Verificación en dos pasos activada correctamente.";

        /// <summary>Mensaje SeguridadCuentaRegenerarCodigos.</summary>
        public const string SeguridadCuentaRegenerarCodigos = "Códigos de recuperación generados correctamente.";

        /// <summary>Mensaje SeguridadCuentaDesactivarMfa.</summary>
        public const string SeguridadCuentaDesactivarMfa = "Desactivación de verificación en dos pasos procesada.";

        /// <summary>Mensaje SeguridadCuentaEnviarCodigoTelefono.</summary>
        public const string SeguridadCuentaEnviarCodigoTelefono = "Solicitud de código al teléfono procesada.";

        /// <summary>Mensaje SeguridadCuentaVerificarTelefono.</summary>
        public const string SeguridadCuentaVerificarTelefono = "Verificación del teléfono procesada.";

        /// <summary>Mensaje SeguridadCuentaActividad.</summary>
        public const string SeguridadCuentaActividad = "Actividad de seguridad consultada correctamente.";

        /// <summary>Mensaje SeguridadCuentaReautenticar.</summary>
        public const string SeguridadCuentaReautenticar = "Identidad verificada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoRegistrar.</summary>
        public const string SolicitudesPlanPersonalizadoRegistrar = "Solicitud de plan personalizado registrada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoRetirar.</summary>
        public const string SolicitudesPlanPersonalizadoRetirar = "Retiro de solicitud procesado.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoObtenerPropuesta.</summary>
        public const string SolicitudesPlanPersonalizadoObtenerPropuesta = "Propuesta personalizada consultada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoHistorial.</summary>
        public const string SolicitudesPlanPersonalizadoHistorial = "Historial de propuestas consultado correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCotizarInmediata.</summary>
        public const string SolicitudesPlanPersonalizadoCotizarInmediata = "Cotización personalizada consultada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoAceptar.</summary>
        public const string SolicitudesPlanPersonalizadoAceptar = "Aceptación de propuesta procesada.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrden.</summary>
        public const string SolicitudesPlanPersonalizadoCrearOrden = "Orden de propuesta creada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoCrearOrdenInmediata.</summary>
        public const string SolicitudesPlanPersonalizadoCrearOrdenInmediata = "Orden personalizada creada correctamente.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoAplicarGratuita.</summary>
        public const string SolicitudesPlanPersonalizadoAplicarGratuita = "Aplicación de propuesta procesada.";

        /// <summary>Mensaje SolicitudesPlanPersonalizadoListar.</summary>
        public const string SolicitudesPlanPersonalizadoListar = "Solicitudes de planes personalizados consultadas correctamente.";

        /// <summary>Mensaje SuscripcionConsultarMediosPago.</summary>
        public const string SuscripcionConsultarMediosPago = "Medios de pago consultados correctamente.";

        /// <summary>Mensaje SuscripcionConsultarTransferencia.</summary>
        public const string SuscripcionConsultarTransferencia = "Datos de transferencia consultados correctamente.";

        /// <summary>Mensaje SuscripcionListarPlanes.</summary>
        public const string SuscripcionListarPlanes = "Planes de suscripción consultados correctamente.";

        /// <summary>Mensaje SuscripcionObtener.</summary>
        public const string SuscripcionObtener = "Suscripción consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizar.</summary>
        public const string SuscripcionCotizar = "Cotización consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizarCupon.</summary>
        public const string SuscripcionCotizarCupon = "Cotización del cupón consultada correctamente.";

        /// <summary>Mensaje SuscripcionCotizarCambio.</summary>
        public const string SuscripcionCotizarCambio = "Cotización del cambio de plan consultada correctamente.";

        /// <summary>Mensaje SuscripcionCrearOrden.</summary>
        public const string SuscripcionCrearOrden = "Orden de contratación creada correctamente.";

        /// <summary>Mensaje SuscripcionCrearOrdenConCupon.</summary>
        public const string SuscripcionCrearOrdenConCupon = "Orden con cupón creada correctamente.";

        /// <summary>Mensaje SuscripcionAplicarCuponSinCobro.</summary>
        public const string SuscripcionAplicarCuponSinCobro = "Aplicación del cupón procesada.";

        /// <summary>Mensaje SuscripcionLiberarCupon.</summary>
        public const string SuscripcionLiberarCupon = "Liberación del cupón procesada.";

        /// <summary>Mensaje SuscripcionCrearOrdenCambio.</summary>
        public const string SuscripcionCrearOrdenCambio = "Orden de cambio de plan creada correctamente.";

        /// <summary>Mensaje SuscripcionAceptarOrdenCambio.</summary>
        public const string SuscripcionAceptarOrdenCambio = "Aceptación de orden procesada.";

        /// <summary>Mensaje SuscripcionAplicarCambioSinCobro.</summary>
        public const string SuscripcionAplicarCambioSinCobro = "Cambio de plan procesado.";

        /// <summary>Mensaje SuscripcionListarOrdenes.</summary>
        public const string SuscripcionListarOrdenes = "Órdenes de contratación consultadas correctamente.";

        /// <summary>Mensaje SuscripcionPrepararCheckout.</summary>
        public const string SuscripcionPrepararCheckout = "Proceso de pago preparado correctamente.";

        /// <summary>Mensaje SuscripcionObtenerCheckout.</summary>
        public const string SuscripcionObtenerCheckout = "Proceso de pago consultado correctamente.";

        /// <summary>Mensaje SuscripcionVerificarPago.</summary>
        public const string SuscripcionVerificarPago = "Verificación de pago procesada.";

        /// <summary>Mensaje SuscripcionConciliarPago.</summary>
        public const string SuscripcionConciliarPago = "Conciliación de pago procesada.";

        /// <summary>Mensaje SuscripcionCrearCargo.</summary>
        public const string SuscripcionCrearCargo = "Solicitud de cargo procesada.";

        /// <summary>Mensaje SuscripcionPrepararSesionIzipay.</summary>
        public const string SuscripcionPrepararSesionIzipay = "Sesión de pago preparada correctamente.";

        /// <summary>Mensaje SuscripcionConsultarIzipay.</summary>
        public const string SuscripcionConsultarIzipay = "Estado de la sesión de pago consultado correctamente.";

        /// <summary>Mensaje SuscripcionContinuarCargo.</summary>
        public const string SuscripcionContinuarCargo = "Continuación del cargo procesada.";

        /// <summary>Mensaje SuscripcionConsultarCargo.</summary>
        public const string SuscripcionConsultarCargo = "Estado del cargo consultado correctamente.";

        /// <summary>Mensaje SuscripcionRegistrarVoucher.</summary>
        public const string SuscripcionRegistrarVoucher = "Voucher de transferencia registrado correctamente.";

        /// <summary>Mensaje SuscripcionObtenerVoucher.</summary>
        public const string SuscripcionObtenerVoucher = "Voucher de transferencia consultado correctamente.";

        /// <summary>Mensaje TarjetasPagoCondiciones.</summary>
        public const string TarjetasPagoCondiciones = "Condiciones de tarjetas consultadas correctamente.";

        /// <summary>Mensaje TarjetasPagoListar.</summary>
        public const string TarjetasPagoListar = "Tarjetas de pago consultadas correctamente.";

        /// <summary>Mensaje TarjetasPagoRegistrar.</summary>
        public const string TarjetasPagoRegistrar = "Registro de tarjeta procesado.";

        /// <summary>Mensaje TarjetasPagoAceptacion.</summary>
        public const string TarjetasPagoAceptacion = "Aceptación de condiciones consultada correctamente.";

        /// <summary>Mensaje TarjetasPagoDeshabilitar.</summary>
        public const string TarjetasPagoDeshabilitar = "Deshabilitación de tarjeta procesada.";

        /// <summary>Mensaje TarjetasPagoEliminarEnProveedor.</summary>
        public const string TarjetasPagoEliminarEnProveedor = "Solicitud de eliminación de tarjeta procesada.";


        /// <summary>Mensaje ApiKeysListar.</summary>
        public const string ApiKeysListar = "Claves de API consultadas correctamente.";

        /// <summary>Mensaje ApiKeysCrear.</summary>
        public const string ApiKeysCrear = "Clave de API creada correctamente.";

        /// <summary>Mensaje ApiKeysRevocar.</summary>
        public const string ApiKeysRevocar = "Revocación de clave de API procesada.";

        /// <summary>Mensaje AuditoriaEmpresaListar.</summary>
        public const string AuditoriaEmpresaListar = "Actividad de la empresa consultada correctamente.";

        /// <summary>Mensaje CatalogoProductosBuscarProductos.</summary>
        public const string CatalogoProductosBuscarProductos = "Productos SUNAT consultados correctamente.";

        /// <summary>Mensaje CatalogoProductosValidarProducto.</summary>
        public const string CatalogoProductosValidarProducto = "Consulta del producto SUNAT completada.";

        /// <summary>Mensaje CatalogosObtener.</summary>
        public const string CatalogosObtener = "Catálogo consultado correctamente.";

        /// <summary>Mensaje CatalogoUbigeosBuscarUbigeos.</summary>
        public const string CatalogoUbigeosBuscarUbigeos = "Ubigeos consultados correctamente.";

        /// <summary>Mensaje CredencialesEmpresaObtener.</summary>
        public const string CredencialesEmpresaObtener = "Configuración de credenciales consultada correctamente.";

        /// <summary>Mensaje CredencialesEmpresaGuardar.</summary>
        public const string CredencialesEmpresaGuardar = "Credenciales de la empresa actualizadas correctamente.";

        /// <summary>Mensaje LotesListar.</summary>
        public const string LotesListar = "Lotes consultados correctamente.";

        /// <summary>Mensaje LotesObtener.</summary>
        public const string LotesObtener = "Lote consultado correctamente.";

        /// <summary>Mensaje MiPerfilObtener.</summary>
        public const string MiPerfilObtener = "Perfil consultado correctamente.";

        /// <summary>Mensaje MiPerfilActualizar.</summary>
        public const string MiPerfilActualizar = "Perfil actualizado correctamente.";

        /// <summary>Mensaje PanelObtenerEmpresa.</summary>
        public const string PanelObtenerEmpresa = "Indicadores de la empresa consultados correctamente.";

        /// <summary>Mensaje PanelObtenerMultiempresa.</summary>
        public const string PanelObtenerMultiempresa = "Indicadores multiempresa consultados correctamente.";

        /// <summary>Mensaje PanelObtenerVentas.</summary>
        public const string PanelObtenerVentas = "Reporte de ventas consultado correctamente.";

        /// <summary>Mensaje PlataformaAccesoListar.</summary>
        public const string PlataformaAccesoListar = "Accesos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaAuditoriaAuditoria.</summary>
        public const string PlataformaAuditoriaAuditoria = "Auditoría de plataforma consultada correctamente.";

        /// <summary>Mensaje PlataformaAuditoriaEventosTecnicos.</summary>
        public const string PlataformaAuditoriaEventosTecnicos = "Eventos técnicos consultados correctamente.";

        /// <summary>Mensaje PlataformaCuponesListar.</summary>
        public const string PlataformaCuponesListar = "Cupones consultados correctamente.";

        /// <summary>Mensaje PlataformaCuponesCrear.</summary>
        public const string PlataformaCuponesCrear = "Cupón registrado correctamente.";

        /// <summary>Mensaje PlataformaCuponesDesactivar.</summary>
        public const string PlataformaCuponesDesactivar = "Desactivación del cupón procesada.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaListar.</summary>
        public const string PlataformaDestinosTransferenciaListar = "Destinos de transferencia consultados correctamente.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaCrear.</summary>
        public const string PlataformaDestinosTransferenciaCrear = "Destino de transferencia registrado correctamente.";

        /// <summary>Mensaje PlataformaDestinosTransferenciaDesactivar.</summary>
        public const string PlataformaDestinosTransferenciaDesactivar = "Desactivación del destino de transferencia procesada.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasListar.</summary>
        public const string PlataformaEntidadesFinancierasListar = "Entidades financieras consultadas correctamente.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasCrear.</summary>
        public const string PlataformaEntidadesFinancierasCrear = "Entidad financiera registrada correctamente.";

        /// <summary>Mensaje PlataformaEntidadesFinancierasActualizar.</summary>
        public const string PlataformaEntidadesFinancierasActualizar = "Entidad financiera actualizada correctamente.";

        /// <summary>Mensaje PlataformaPermisosListar.</summary>
        public const string PlataformaPermisosListar = "Permisos de plataforma consultados correctamente.";

        /// <summary>Mensaje PlataformaPermisosCambiar.</summary>
        public const string PlataformaPermisosCambiar = "Permisos de plataforma actualizados correctamente.";

        /// <summary>Mensaje PlataformaPlanesListar.</summary>
        public const string PlataformaPlanesListar = "Planes comerciales consultados correctamente.";

        /// <summary>Mensaje PlataformaPlanesActualizar.</summary>
        public const string PlataformaPlanesActualizar = "Plan comercial actualizado correctamente.";

        /// <summary>Mensaje PlataformaPlanesActualizarBeneficios.</summary>
        public const string PlataformaPlanesActualizarBeneficios = "Beneficios del plan actualizados correctamente.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoCerrar.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoCerrar = "Cierre de solicitud procesado.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoProponer.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoProponer = "Propuesta personalizada registrada correctamente.";

        /// <summary>Mensaje PlataformaSolicitudesPlanPersonalizadoListar.</summary>
        public const string PlataformaSolicitudesPlanPersonalizadoListar = "Solicitudes personalizadas consultadas correctamente.";

        /// <summary>Mensaje PlataformaVouchersListar.</summary>
        public const string PlataformaVouchersListar = "Vouchers pendientes consultados correctamente.";

        /// <summary>Mensaje PlataformaVouchersListarResueltos.</summary>
        public const string PlataformaVouchersListarResueltos = "Vouchers resueltos consultados correctamente.";

        /// <summary>Mensaje PlataformaVouchersResolver.</summary>
        public const string PlataformaVouchersResolver = "Revisión del voucher procesada.";

        /// <summary>Mensaje RenovacionAutorizacionCondiciones.</summary>
        public const string RenovacionAutorizacionCondiciones = "Condiciones de renovación consultadas correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionProyectar.</summary>
        public const string RenovacionAutorizacionProyectar = "Proyección de renovación consultada correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionObtener.</summary>
        public const string RenovacionAutorizacionObtener = "Autorización de renovación consultada correctamente.";

        /// <summary>Mensaje RenovacionAutorizacionAutorizar.</summary>
        public const string RenovacionAutorizacionAutorizar = "Autorización de renovación procesada.";

        /// <summary>Mensaje RenovacionAutorizacionRevocar.</summary>
        public const string RenovacionAutorizacionRevocar = "Revocación de renovación procesada.";

        /// <summary>Mensaje PlataformaPermisosBuscar.</summary>
        public const string PlataformaPermisosBuscar = "Usuario encontrado.";

        /// <summary>Mensaje PlataformaPermisosListarAsignados.</summary>
        public const string PlataformaPermisosListarAsignados = "Asignaciones de plataforma consultadas correctamente.";

        /// <summary>Mensaje PlataformaPanelRehabilitarPeriodos.</summary>
        public const string PlataformaPanelRehabilitarPeriodos = "Períodos rehabilitados correctamente.";

        /// <summary>Mensaje PlataformaPanelTendencias.</summary>
        public const string PlataformaPanelTendencias = "Tendencias de la plataforma consultadas correctamente.";
    }
}