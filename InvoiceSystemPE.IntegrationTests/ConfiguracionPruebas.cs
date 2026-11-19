namespace InvoiceSystemPE.IntegrationTests;

/// <summary>
/// Configuración común a todas las pruebas de integración. La API corre en Development, donde los correos se guardan
/// en una carpeta local; aquí se desactiva el envío para no escribir archivos en el equipo. Las pruebas que necesitan
/// leer un correo reemplazan <c>IServicioCorreo</c> por un doble.
/// </summary>
[SetUpFixture]
public sealed class ConfiguracionPruebas
{
    /// <summary>Desactiva el envío de correos antes de crear cualquier API de prueba.</summary>
    [OneTimeSetUp]
    public void Preparar()
    {
        Environment.SetEnvironmentVariable("Correo__Transporte", "Deshabilitado");
    }

    /// <summary>Restaura la variable al terminar.</summary>
    [OneTimeTearDown]
    public void Limpiar()
    {
        Environment.SetEnvironmentVariable("Correo__Transporte", null);
    }
}