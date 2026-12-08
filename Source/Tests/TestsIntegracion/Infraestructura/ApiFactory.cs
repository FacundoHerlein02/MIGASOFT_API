using System.Security.Cryptography;
using BizSeguridad.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// La API real (Program.cs, DI, FluentValidation, middleware) corriendo en memoria contra la base de tests.
/// <paramref name="ajustes"/> pisa valores de configuración (p. ej. un límite de logins bajo para probarlo).
/// </summary>
internal sealed class ApiFactory(string cadenaTests, IReadOnlyDictionary<string, string>? ajustes = null)
    : WebApplicationFactory<Program>
{
    // Program.cs no arranca sin clave de firma: cada corrida usa una al azar, que no queda en ningún lado.
    internal static readonly string ClaveFirma = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    // Todos los tests llegan desde la misma "IP": sin esto, el límite de logins por minuto cortaría la suite.
    private const string IngresosPorMinutoTests = "100000";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Program.cs exige la connection string al arrancar; en una máquina sin user-secrets sale de acá.
        builder.UseSetting("ConnectionStrings:DefaultConnection", cadenaTests);
        builder.UseSetting("Autenticacion:ClaveFirma", ClaveFirma);
        builder.UseSetting("Autenticacion:IngresosPorMinutoPorIp", IngresosPorMinutoTests);
        // El log de los tests no se mezcla con el de la API. No va por UseSetting: la factory pasa esos valores como
        // argumentos de línea de comandos y deja "Serilog:WriteTo:1" = "", que Serilog toma como nombre de sink y
        // descarta el File (el log de los tests no se escribía).
        builder.ConfigureAppConfiguration(configuracion => configuracion.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Serilog:WriteTo:1:Args:path"] = Path.Combine(AppContext.BaseDirectory, "logs", "tests-.log")
        }));
        foreach (var (clave, valor) in ajustes ?? new Dictionary<string, string>())
            builder.UseSetting(clave, valor);

        builder.ConfigureTestServices(services =>
        {
            // En Development los user-secrets traen la base de desarrollo: se reemplaza la configuración del DbContext
            // entera, así ningún request de los tests puede escribir fuera de la base de tests.
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlServer(cadenaTests));
            // Igual al real, pero un test puede detener un request en la verificación de la clave (carreras).
            services.RemoveAll<IHasherClaves>();
            services.AddSingleton<IHasherClaves, HasherConPausa>();
        });
    }
}
