namespace InvoiceSystemPE.Documents.Documents;

/// <summary>
/// Lee el ancho y el alto de una imagen PNG o JPG desde su cabecera, sin decodificarla, para decidir cómo acomodar el logo.
/// </summary>
internal static class ImageProportion
{
    /// <summary>Proporción ancho / alto de la imagen.</summary>
    /// <param name="image">Contenido PNG o JPG.</param>
    /// <returns>La proporción, o <c>0</c> si no se pudo leer.</returns>
    public static double Read(byte[] image)
    {
        var (width, high) = Dimensions(image);
        return high > 0 ? (double)width / high : 0;
    }

    /// <summary>Ancho y alto en píxeles.</summary>
    /// <param name="image">Contenido PNG o JPG.</param>
    /// <returns>Las dimensiones, o (0, 0) si no se reconoce el formato.</returns>
    private static (int Width, int High) Dimensions(byte[] image)
    {
        if (image is null || image.Length < 24)
        {
            return (0, 0);
        }

        // PNG: la cabecera IHDR guarda ancho y alto (4 bytes cada uno, big-endian) desde el byte 16.
        if (image[0] == 0x89 && image[1] == 0x50 && image[2] == 0x4E && image[3] == 0x47)
        {
            return (Integer(image, 16, 4), Integer(image, 20, 4));
        }

        return image[0] == 0xFF && image[1] == 0xD8 ? JpgDimensions(image) : (0, 0);
    }

    /// <summary>JPG: recorre los segmentos hasta el marcador SOF, que guarda alto y ancho.</summary>
    /// <param name="image">Contenido JPG.</param>
    /// <returns>Las dimensiones, o (0, 0) si no se encuentran.</returns>
    private static (int Width, int High) JpgDimensions(byte[] image)
    {
        var i = 2;
        while (i + 9 < image.Length)
        {
            if (image[i] != 0xFF)
            {
                return (0, 0);
            }

            var marker = image[i + 1];
            var longValue = Integer(image, i + 2, 2);
            var isSof = marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
            if (isSof)
            {
                return (Integer(image, i + 7, 2), Integer(image, i + 5, 2));
            }

            i += 2 + longValue;
        }

        return (0, 0);
    }

    /// <summary>Entero big-endian.</summary>
    /// <param name="data">Bytes.</param>
    /// <param name="start">Posición del primer byte.</param>
    /// <param name="bytes">Cantidad de bytes (2 o 4).</param>
    /// <returns>El valor.</returns>
    private static int Integer(byte[] data, int start, int bytes)
    {
        var value = 0;
        for (var k = 0; k < bytes; k++)
        {
            value = (value << 8) | data[start + k];
        }

        return value;
    }
}