using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Connection string de la base de tests. Los tests borran todos los datos de esa base, así que solo se acepta
/// una base cuyo nombre termine en "_Tests": nunca pueden apuntar a la base de desarrollo.
/// </summary>
internal static partial class ConexionTests
{
    public const string SufijoObligatorio = "_Tests";

    /// <summary>
    /// 1) "ConnectionStrings:Tests" (user-secrets de ApiWeb o variable de entorno ConnectionStrings__Tests), o
    /// 2) la "DefaultConnection" de desarrollo con la base cambiada a &lt;base&gt;_Tests (MIGASOFT → MIGASOFT_Tests).
    /// </summary>
    public static string Resolver()
    {
        var configuracion = new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var cadena = configuracion.GetConnectionString("Tests");
        if (string.IsNullOrWhiteSpace(cadena))
        {
            var desarrollo = configuracion.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(desarrollo))
                throw new InvalidOperationException(
                    "Falta la connection string de tests: configurá 'ConnectionStrings:Tests' o 'ConnectionStrings:DefaultConnection' " +
                    "en los user-secrets de ApiWeb o en variables de entorno.");

            var derivada = new SqlConnectionStringBuilder(desarrollo);
            derivada.InitialCatalog += SufijoObligatorio;
            cadena = derivada.ConnectionString;
        }

        var nombre = new SqlConnectionStringBuilder(cadena).InitialCatalog;
        if (!NombreSeguro().IsMatch(nombre))
            throw new InvalidOperationException(
                $"La base de tests '{nombre}' no termina en '{SufijoObligatorio}'. Los tests borran sus datos: se cancela la corrida.");

        return cadena;
    }

    // Solo letras, números y guión bajo: el nombre se usa entre corchetes en CREATE/DROP DATABASE.
    [GeneratedRegex(@"^\w+_Tests$", RegexOptions.IgnoreCase)]
    private static partial Regex NombreSeguro();
}
