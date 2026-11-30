using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Arma la base de tests con los mismos scripts de DataBase/Tablas que se aplican a la base real (DB-first).
/// Guarda una huella de los scripts en la base: si no cambiaron, no la vuelve a crear y la corrida arranca enseguida.
/// </summary>
internal static partial class EsquemaTests
{
    // Subirla obliga a recrear la base aunque los scripts no hayan cambiado (p. ej. si cambia cómo se arma).
    private const int VersionDelArmado = 1;

    private const string PropiedadHuella = "HuellaEsquemaTests";

    private static readonly string CarpetaScripts = Path.Combine(AppContext.BaseDirectory, "Esquema");

    /// <summary>Tablas que sus scripts ya cargan con datos semilla (p. ej. Provincia). La limpieza entre tests no las toca.</summary>
    public static IReadOnlyList<string> TablasConSemilla()
    {
        var scripts = LeerScripts();
        return [.. scripts.Keys.Where(tabla => InsertsDeSemilla().Matches(scripts[tabla])
            .Any(m => m.Groups[1].Value.Equals(tabla, StringComparison.OrdinalIgnoreCase)))];
    }

    public static async Task PrepararAsync(string cadena, CancellationToken ct)
    {
        var scripts = LeerScripts();
        var huella = CalcularHuella(scripts);

        var datos = new SqlConnectionStringBuilder(cadena);
        var nombre = datos.InitialCatalog;
        var maestra = new SqlConnectionStringBuilder(cadena) { InitialCatalog = "master" };

        await using (var master = new SqlConnection(maestra.ConnectionString))
        {
            await master.OpenAsync(ct);
            if (await LeerHuellaAsync(master, nombre, ct) == huella)
                return;

            await EjecutarAsync(master, $"""
                IF DB_ID(N'{nombre}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{nombre}];
                END
                CREATE DATABASE [{nombre}] COLLATE Modern_Spanish_CI_AS;
                """, ct);
            // Misma configuración de la base real (DataBase/MIGASOFT.sql) que cambia el comportamiento de las consultas.
            await EjecutarAsync(master, $"""
                ALTER DATABASE [{nombre}] SET RECOVERY SIMPLE;
                ALTER DATABASE [{nombre}] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
                """, ct);
        }

        // Un pool viejo puede tener conexiones a la base que se acaba de borrar.
        SqlConnection.ClearAllPools();

        await using var conexion = new SqlConnection(cadena);
        await conexion.OpenAsync(ct);

        foreach (var tabla in OrdenarPorDependencias(scripts))
            foreach (var lote in Lotes(scripts[tabla]))
            {
                try
                {
                    await EjecutarAsync(conexion, lote, ct);
                }
                catch (SqlException ex)
                {
                    throw new InvalidOperationException($"Falló el script {tabla}.sql al armar la base de tests: {ex.Message}", ex);
                }
            }

        await EjecutarAsync(conexion,
            $"EXEC sys.sp_addextendedproperty @name = N'{PropiedadHuella}', @value = N'{huella}';", ct);
    }

    private static Dictionary<string, string> LeerScripts() =>
        Directory.GetFiles(CarpetaScripts, "*.sql")
            .ToDictionary(ruta => Path.GetFileNameWithoutExtension(ruta), File.ReadAllText, StringComparer.OrdinalIgnoreCase);

    private static string CalcularHuella(Dictionary<string, string> scripts)
    {
        var contenido = new StringBuilder($"v{VersionDelArmado}");
        foreach (var tabla in scripts.Keys.Order(StringComparer.OrdinalIgnoreCase))
            contenido.Append('|').Append(tabla).Append('|').Append(scripts[tabla]);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(contenido.ToString())));
    }

    private static async Task<string?> LeerHuellaAsync(SqlConnection master, string nombre, CancellationToken ct)
    {
        await using var existe = new SqlCommand("SELECT DB_ID(@nombre)", master);
        existe.Parameters.AddWithValue("@nombre", nombre);
        if (await existe.ExecuteScalarAsync(ct) is DBNull or null)
            return null;

        await using var leer = new SqlCommand(
            $"SELECT CAST(value AS nvarchar(100)) FROM [{nombre}].sys.extended_properties WHERE class = 0 AND name = @propiedad",
            master);
        leer.Parameters.AddWithValue("@propiedad", PropiedadHuella);
        return await leer.ExecuteScalarAsync(ct) as string;
    }

    /// <summary>Cada tabla después de las que referencia con FOREIGN KEY, igual que habría que aplicarlas a mano.</summary>
    private static List<string> OrdenarPorDependencias(Dictionary<string, string> scripts)
    {
        var dependencias = scripts.ToDictionary(
            s => s.Key,
            s => Referencias().Matches(s.Value).Select(m => m.Groups[1].Value)
                .Where(r => !r.Equals(s.Key, StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);

        var orden = new List<string>();
        var visitadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var enCurso = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Visitar(string tabla)
        {
            if (visitadas.Contains(tabla))
                return;
            if (!enCurso.Add(tabla))
                throw new InvalidOperationException($"Las FOREIGN KEY de DataBase/Tablas forman un ciclo en {tabla}.");
            if (!dependencias.TryGetValue(tabla, out var referenciadas))
                throw new InvalidOperationException($"Una FOREIGN KEY referencia a {tabla}, pero no existe DataBase/Tablas/{tabla}.sql.");

            foreach (var referenciada in referenciadas.Order(StringComparer.OrdinalIgnoreCase))
                Visitar(referenciada);

            enCurso.Remove(tabla);
            visitadas.Add(tabla);
            orden.Add(tabla);
        }

        foreach (var tabla in scripts.Keys.Order(StringComparer.OrdinalIgnoreCase))
            Visitar(tabla);

        return orden;
    }

    // Los scripts traen "USE MIGASOFT" (la base real) y se separan en lotes con "GO", que no es T-SQL sino de SSMS/sqlcmd.
    private static IEnumerable<string> Lotes(string script) =>
        SeparadorGo().Split(UsoDeBase().Replace(script, string.Empty))
            .Where(lote => !string.IsNullOrWhiteSpace(lote));

    private static async Task EjecutarAsync(SqlConnection conexion, string sql, CancellationToken ct)
    {
        await using var comando = new SqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync(ct);
    }

    [GeneratedRegex(@"REFERENCES\s+(?:dbo\.)?\[?(\w+)\]?", RegexOptions.IgnoreCase)]
    private static partial Regex Referencias();

    // Solo los INSERT activos: los comentados empiezan con "--" y no matchean el inicio de línea.
    [GeneratedRegex(@"^\s*INSERT\s+INTO\s+(?:dbo\.)?\[?(\w+)\]?", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex InsertsDeSemilla();

    [GeneratedRegex(@"^\s*GO\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex SeparadorGo();

    [GeneratedRegex(@"^\s*USE\s+\[?\w+\]?\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex UsoDeBase();
}
