using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Infrastructure.Correo;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Plantillas de correo: cada operación arma su asunto, su HTML y su texto; los datos del usuario van escapados y los
/// enlaces llevan el token en el fragmento.
/// </summary>
[TestFixture]
public class PlantillasCorreoTests
{
    private static readonly OpcionesEnvioCorreo Opciones = new()
    {
        NombreRemitente = "InvoiceSystem",
        UrlAplicacion = "https://app.ejemplo.pe",
        CorreoSoporte = "soporte@ejemplo.pe"
    };

    private readonly PlantillasCorreo _plantillas = new(Opciones);

    /// <summary>Todos los mensajes tienen plantilla y sin marcadores sin reemplazar.</summary>
    [Test]
    public void Cada_mensaje_tiene_su_plantilla()
    {
        MensajeCorreo[] mensajes =
        [
            new CorreoConfirmacion("a@ejemplo.pe", "Ana", "tok1", 1440),
            new CorreoRestablecimientoClave("a@ejemplo.pe", "Ana", "tok2", 30),
            new CorreoInvitacion("a@ejemplo.pe", "Ana", "Comercial Andina SAC", "Luis Pérez Gómez", "tok3", 1440),
            new CorreoCodigo("a@ejemplo.pe", "Ana", PropositoCodigoVerificacion.ConfirmacionCorreo, "123456", 15),
            new CorreoAvisoSeguridad("a@ejemplo.pe", "Ana", TipoAvisoSeguridad.ClaveCambiada, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Chrome"),
            new CorreoComprobante("c@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica", "F001-00000122",
                new DateOnly(2027, 1, 15), "PEN", 1180m, [new AdjuntoCorreo("F001-122.pdf", "application/pdf", [1, 2, 3])]),
            new CorreoAlerta("a@ejemplo.pe", "Ana", "Tu certificado digital está por vencer", "Vence en 7 días.", "/configuracion/certificado")
        ];

        foreach (var mensaje in mensajes)
        {
            var correo = _plantillas.Armar(mensaje);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(correo.Asunto, Is.Not.Empty, mensaje.GetType().Name);
                Assert.That(correo.Html, Does.Not.Contain("{{"), mensaje.GetType().Name);
                Assert.That(correo.Texto, Does.Not.Contain("{{"), mensaje.GetType().Name);
                Assert.That(correo.Html, Does.Contain("Ana").Or.Contain("Cliente SAC"), mensaje.GetType().Name);
                Assert.That(correo.Texto, Does.Contain("soporte@ejemplo.pe"), mensaje.GetType().Name);
            }
        }
    }

    /// <summary>Los correos de cuenta conservan sus textos y sustituyen sus variables en ambos formatos.</summary>
    [Test]
    public void Correos_de_cuenta_conservan_las_instrucciones()
    {
        var confirmacion = _plantillas.Armar(new CorreoConfirmacion("a@ejemplo.pe", "Ana", "abc", 30));
        var recuperacion = _plantillas.Armar(new CorreoRestablecimientoClave("a@ejemplo.pe", "Ana", "xyz", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmacion.Html, Does.Contain("Hola, Ana. Confirma que este correo es tuyo"));
            Assert.That(confirmacion.Texto, Does.Contain("Abre este enlace para confirmarlo (vence en 30 minutos y sirve una sola vez):"));
            Assert.That(recuperacion.Html, Does.Contain("Hola, Ana. Recibimos un pedido para recuperar el acceso a tu cuenta."));
            Assert.That(recuperacion.Texto, Does.Contain("Abre este enlace para crear una contraseña nueva (vence en 15 minutos y sirve una sola vez):"));
            Assert.That(recuperacion.Html, Does.Contain("Si no lo pediste, ignora este correo: tu contraseña no cambia."));
        }
    }
    /// <summary>Los enlaces llevan el token en el fragmento (#token), nunca como parámetro de la URL.</summary>
    [Test]
    public void Los_enlaces_llevan_el_token_en_el_fragmento()
    {
        var confirmacion = _plantillas.Armar(new CorreoConfirmacion("a@ejemplo.pe", "Ana", "abc123", 1440));
        var restablecimiento = _plantillas.Armar(new CorreoRestablecimientoClave("a@ejemplo.pe", "Ana", "xyz789", 30));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmacion.Texto, Does.Contain("https://app.ejemplo.pe/auth/confirm-email#token=abc123"));
            Assert.That(restablecimiento.Texto, Does.Contain("https://app.ejemplo.pe/auth/reset-password#token=xyz789"));
            Assert.That(confirmacion.Html + restablecimiento.Html, Does.Not.Contain("?token="));
        }
    }

    /// <summary>El texto que escribe el usuario (nombre, razón social) se escapa en el HTML.</summary>
    [Test]
    public void Escapa_los_datos_del_usuario()
    {
        var correo = _plantillas.Armar(new CorreoCodigo("a@ejemplo.pe", "<script>alert(1)</script>", PropositoCodigoVerificacion.RecuperacionClave, "654321", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(correo.Html, Does.Not.Contain("<script>"));
            Assert.That(correo.Html, Does.Contain("&lt;script&gt;"));
            Assert.That(correo.Html, Does.Contain("654321"));
        }
    }

    /// <summary>Los avisos y comprobantes conservan sus mensajes y escapan los datos visibles.</summary>
    [Test]
    public void Aviso_y_comprobante_conservan_las_leyendas()
    {
        var aviso = _plantillas.Armar(new CorreoAvisoSeguridad("a@ejemplo.pe", "Ana", TipoAvisoSeguridad.ClaveCambiada, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Chrome/123 Windows"));
        var avisoLocal = _plantillas.Armar(new CorreoAvisoSeguridad("a@ejemplo.pe", "Ana", TipoAvisoSeguridad.ClaveCambiada, DateTime.UtcNow, "::1", null));
        var avisoIpv4 = _plantillas.Armar(new CorreoAvisoSeguridad("a@ejemplo.pe", "Ana", TipoAvisoSeguridad.ClaveCambiada, DateTime.UtcNow, "::ffff:190.12.1.8", null));
        var comprobante = _plantillas.Armar(new CorreoComprobante("c@ejemplo.pe", "Ana", "<Empresa>", "20123456789", "Factura electrónica", "F001-1", new DateOnly(2027, 1, 15), "PEN", 118m, []));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(aviso.Html, Does.Contain("Si fuiste tú, no tienes que hacer nada."));
            Assert.That(aviso.Texto, Does.Contain("Chrome en Windows"));
            Assert.That(avisoLocal.Texto, Does.Contain("Este mismo equipo (localhost)"));
            Assert.That(avisoIpv4.Texto, Does.Contain("190.12.1.8").And.Not.Contain("::ffff"));
            Assert.That(comprobante.Asunto, Is.EqualTo("Factura electrónica F001-1 de <Empresa>"));
            Assert.That(aviso.Texto, Does.Contain("revisa la seguridad de tu cuenta cuanto antes:"));
            Assert.That(System.Net.WebUtility.HtmlDecode(comprobante.Html), Does.Contain("<Empresa> te envía su factura electrónica"));
            Assert.That(comprobante.Html, Does.Not.Contain("<Empresa>"));
            Assert.That(comprobante.Texto, Does.Contain("comunícate con <Empresa>."));
            Assert.That(comprobante.Texto, Does.Contain("Mensaje automático de InvoiceSystem; no lo respondas."));
        }
    }
    /// <summary>El comprobante va con sus adjuntos y la alerta con el botón a la aplicación.</summary>
    [Test]
    public void Comprobante_con_adjuntos_y_alerta_con_boton()
    {
        var comprobante = _plantillas.Armar(new CorreoComprobante("c@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica",
            "F001-00000122", new DateOnly(2027, 1, 15), "PEN", 1180m, [new AdjuntoCorreo("F001-122.pdf", "application/pdf", [1])]));
        var alerta = _plantillas.Armar(new CorreoAlerta("a@ejemplo.pe", "Ana", "Certificado por vencer", "Vence pronto.", "/configuracion/certificado"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comprobante.Adjuntos, Has.Count.EqualTo(1));
            Assert.That(comprobante.Asunto, Does.Contain("F001-00000122"));
            Assert.That(alerta.Html, Does.Contain("https://app.ejemplo.pe/configuracion/certificado"));
        }
    }

    /// <summary>El pie firma con la empresa, su sitio web enlazado y el correo de soporte.</summary>
    [Test]
    public void El_pie_lleva_la_firma_de_la_empresa_con_su_web_y_el_soporte()
    {
        var plantillas = new PlantillasCorreo(new OpcionesEnvioCorreo
        {
            NombreRemitente = "InvoiceSystem",
            UrlAplicacion = "https://app.ejemplo.pe",
            CorreoSoporte = "soporte@ziaron.com",
            UrlEmpresa = "https://ziaron.com"
        });

        var correo = plantillas.Armar(new CorreoCodigo("a@ejemplo.pe", "Ana", PropositoCodigoVerificacion.ConfirmacionCorreo, "123456", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(correo.Html, Does.Contain("InvoiceSystem es un producto de ZIARON Technologies · <a class=\"enlace\" href=\"https://ziaron.com/\""));
            Assert.That(correo.Html, Does.Contain(">ziaron.com</a>"));
            Assert.That(correo.Html, Does.Contain("mailto:soporte@ziaron.com"));
            Assert.That(correo.Texto, Does.Contain("InvoiceSystem es un producto de ZIARON Technologies · https://ziaron.com/"));
            Assert.That(correo.Html, Does.Not.Contain("{{"));
            Assert.That(correo.Texto, Does.Not.Contain("{{"));
        }
    }
}