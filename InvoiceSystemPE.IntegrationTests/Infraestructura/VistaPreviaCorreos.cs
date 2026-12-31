using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Infrastructure.Correo;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Genera la vista previa de cada correo con datos ficticios en <c>Correo/Plantillas/VistaPrevia</c>, junto a las
/// plantillas: un <c>.html</c> por correo para abrir en el navegador (modo claro u oscuro). Esa subcarpeta no se incrusta
/// en la API. Se ejecuta a pedido después de cambiar una plantilla:
/// <c>dotnet test InvoiceSystemPE.IntegrationTests --filter "Name=Generar_vista_previa"</c>.
/// </summary>
[TestFixture]
public class VistaPreviaCorreos
{
    /// <summary>Escribe la vista previa de todos los correos.</summary>
    [Test]
    [Explicit("Genera archivos en Correo/Plantillas/VistaPrevia; se ejecuta a pedido.")]
    public void Generar_vista_previa()
    {
        var plantillas = new PlantillasCorreo(new OpcionesEnvioCorreo
        {
            NombreRemitente = "InvoiceSystem",
            UrlAplicacion = "https://facturacion.ziaron.com",
            CorreoSoporte = "soporte@ziaron.com",
            UrlEmpresa = "https://ziaron.com"
        });
        MensajeCorreo[] mensajes =
        [
            new CorreoCodigo("ana@ejemplo.pe", "Ana", PropositoCodigoVerificacion.ConfirmacionCorreo, "482915", 15),
            new CorreoConfirmacion("ana@ejemplo.pe", "Ana", "token-de-ejemplo", 1440),
            new CorreoRestablecimientoClave("ana@ejemplo.pe", "Ana", "token-de-ejemplo", 30),
            new CorreoAvisoSeguridad("ana@ejemplo.pe", "Ana", TipoAvisoSeguridad.ClaveCambiada, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/140.0"),
            new CorreoComprobante("cliente@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica", "F001-00000122",
                new DateOnly(2027, 1, 15), "PEN", 1180m, []),
            new CorreoAlerta("ana@ejemplo.pe", "Ana", "Tu certificado digital está por vencer", "Vence en 7 días.", "/configuracion/certificado")
        ];

        var carpeta = Path.Combine(RaizDelRepositorio(), "InvoiceSystemPE.Infrastructure", "Correo", "Plantillas", "VistaPrevia");
        Directory.CreateDirectory(carpeta);
        foreach (var mensaje in mensajes)
        {
            var correo = plantillas.Armar(mensaje);
            File.WriteAllText(Path.Combine(carpeta, correo.Plantilla + ".html"), correo.Html);
        }

        Assert.That(Directory.GetFiles(carpeta, "*.html"), Has.Length.EqualTo(mensajes.Length));
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "InvoiceSystemPE.sln")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new DirectoryNotFoundException("No se encontró InvoiceSystemPE.sln.");
    }
}