using System.Text;

namespace InvoiceSystemPE.UnitTests.Seed;

/// <summary>
/// Lee las filas de los scripts de semilla (<c>database/seed/*.sql</c>), que las pruebas copian a su carpeta de salida.
/// Así las pruebas verifican el contenido real que se carga en la base.
/// </summary>
internal static class SeedScripts
{
    /// <summary>
    /// Carpeta de los scripts dentro de la salida de las pruebas.
    /// </summary>
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Seed");

    /// <summary>
    /// Texto completo de un script.
    /// </summary>
    /// <param name="file">Nombre del archivo, por ejemplo <c>01-sunat-catalogs.sql</c>.</param>
    /// <returns>El contenido del script.</returns>
    public static string Text(string file)
    {
        return File.ReadAllText(Path.Combine(Folder, file), Encoding.UTF8);
    }

    /// <summary>
    /// Filas que un script inserta en una tabla, con los nombres de columna de su lista <c>VALUES</c>.
    /// </summary>
    /// <param name="file">Nombre del archivo.</param>
    /// <param name="table">Tabla destino tal como aparece en el script, por ejemplo <c>[Catalog].[Ubigeo]</c>.</param>
    /// <returns>Las filas; cada valor es el texto del literal, o <c>null</c>.</returns>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Rows(string file, string table)
    {
        var sql = Text(file);
        var rows = new List<IReadOnlyDictionary<string, string>>();
        var marker = $"INSERT INTO {table} (";
        var position = sql.IndexOf(marker, StringComparison.Ordinal);
        while (position >= 0)
        {
            var start = sql.IndexOf("FROM (VALUES", position, StringComparison.Ordinal) + "FROM (VALUES".Length;
            var tuples = ReadTuples(sql, ref start);
            var aliasStart = sql.IndexOf("AS v (", start, StringComparison.Ordinal) + "AS v (".Length;
            var names = sql[aliasStart..sql.IndexOf(')', aliasStart)]
                .Split(',', StringSplitOptions.TrimEntries)
                .Select(n => n.Trim('[', ']'))
                .ToList();

            rows.AddRange(tuples.Select(t => (IReadOnlyDictionary<string, string>)names
                .Select((name, i) => (name, value: t[i]))
                .ToDictionary(x => x.name, x => x.value, StringComparer.Ordinal)));

            position = sql.IndexOf(marker, start, StringComparison.Ordinal);
        }

        return rows;
    }

    /// <summary>
    /// Lee las tuplas de una lista <c>VALUES</c> hasta su paréntesis de cierre.
    /// </summary>
    /// <param name="sql">Valor de entrada 'sql'.</param>
    /// <param name="index">Posición de lectura; al terminar queda después de la lista.</param>
    /// <returns>Las tuplas leídas.</returns>
    private static List<List<string>> ReadTuples(string sql, ref int index)
    {
        var tuples = new List<List<string>>();
        while (true)
        {
            SkipSpaces(sql, ref index);
            if (sql[index] == ')')
            {
                index++;
                return tuples;
            }

            if (sql[index] == ',')
            {
                index++;
                continue;
            }

            index++; // '('
            var values = new List<string>();
            while (sql[index] != ')')
            {
                SkipSpaces(sql, ref index);
                values.Add(ReadValue(sql, ref index));
                SkipSpaces(sql, ref index);
                if (sql[index] == ',')
                {
                    index++;
                }
            }

            index++;
            tuples.Add(values);
        }
    }

    /// <summary>
    /// Lee un literal: <c>N'texto'</c>, <c>NULL</c>, <c>CAST(NULL AS date)</c> o un número.
    /// </summary>
    /// <param name="sql">Valor de entrada 'sql'.</param>
    /// <param name="index">Posición de lectura.</param>
    /// <returns>El valor, o <c>null</c>.</returns>
    private static string ReadValue(string sql, ref int index)
    {
        if (sql[index] == 'N' && sql[index + 1] == '\'')
        {
            index += 2;
            var text = new StringBuilder();
            while (true)
            {
                if (sql[index] == '\'' && sql[index + 1] == '\'')
                {
                    text.Append('\'');
                    index += 2;
                }
                else if (sql[index] == '\'')
                {
                    index++;
                    return text.ToString();
                }
                else
                {
                    text.Append(sql[index++]);
                }
            }
        }

        foreach (var nullLiteral in new[] { "CAST(NULL AS date)", "NULL" })
        {
            if (string.CompareOrdinal(sql, index, nullLiteral, 0, nullLiteral.Length) == 0)
            {
                index += nullLiteral.Length;
                return null;
            }
        }

        var end = index;
        while (sql[end] != ',' && sql[end] != ')')
        {
            end++;
        }

        var number = sql[index..end].Trim();
        index = end;

        return number;
    }

    /// <summary>
    /// Avanza sobre espacios y saltos de línea.
    /// </summary>
    /// <param name="sql">Valor de entrada 'sql'.</param>
    /// <param name="index">Posición de lectura.</param>
    private static void SkipSpaces(string sql, ref int index)
    {
        while (char.IsWhiteSpace(sql[index]))
        {
            index++;
        }
    }
}