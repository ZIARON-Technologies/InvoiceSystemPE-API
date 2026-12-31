namespace InvoiceSystemPE.Documents.Comprobantes;

/// <summary>
/// Lee el ancho y el alto de una imagen PNG o JPG desde su cabecera, sin decodificarla, para decidir cómo acomodar el logo.
/// </summary>
internal static class ProporcionImagen
{
    /// <summary>Proporción ancho / alto de la imagen.</summary>
    /// <param name="imagen">Contenido PNG o JPG.</param>
    /// <returns>La proporción, o <c>0</c> si no se pudo leer.</returns>
    public static double Leer(byte[] imagen)
    {
        var (ancho, alto) = Dimensiones(imagen);
        return alto > 0 ? (double)ancho / alto : 0;
    }

    /// <summary>Ancho y alto en píxeles.</summary>
    /// <param name="imagen">Contenido PNG o JPG.</param>
    /// <returns>Las dimensiones, o (0, 0) si no se reconoce el formato.</returns>
    private static (int Ancho, int Alto) Dimensiones(byte[] imagen)
    {
        if (imagen is null || imagen.Length < 24)
        {
            return (0, 0);
        }

        // PNG: la cabecera IHDR guarda ancho y alto (4 bytes cada uno, big-endian) desde el byte 16.
        if (imagen[0] == 0x89 && imagen[1] == 0x50 && imagen[2] == 0x4E && imagen[3] == 0x47)
        {
            return (Entero(imagen, 16, 4), Entero(imagen, 20, 4));
        }

        return imagen[0] == 0xFF && imagen[1] == 0xD8 ? DimensionesJpg(imagen) : (0, 0);
    }

    /// <summary>JPG: recorre los segmentos hasta el marcador SOF, que guarda alto y ancho.</summary>
    /// <param name="imagen">Contenido JPG.</param>
    /// <returns>Las dimensiones, o (0, 0) si no se encuentran.</returns>
    private static (int Ancho, int Alto) DimensionesJpg(byte[] imagen)
    {
        var i = 2;
        while (i + 9 < imagen.Length)
        {
            if (imagen[i] != 0xFF)
            {
                return (0, 0);
            }

            var marcador = imagen[i + 1];
            var largo = Entero(imagen, i + 2, 2);
            var esSof = marcador is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
            if (esSof)
            {
                return (Entero(imagen, i + 7, 2), Entero(imagen, i + 5, 2));
            }

            i += 2 + largo;
        }

        return (0, 0);
    }

    /// <summary>Entero big-endian.</summary>
    /// <param name="datos">Bytes.</param>
    /// <param name="inicio">Posición del primer byte.</param>
    /// <param name="bytes">Cantidad de bytes (2 o 4).</param>
    /// <returns>El valor.</returns>
    private static int Entero(byte[] datos, int inicio, int bytes)
    {
        var valor = 0;
        for (var k = 0; k < bytes; k++)
        {
            valor = (valor << 8) | datos[inicio + k];
        }

        return valor;
    }
}