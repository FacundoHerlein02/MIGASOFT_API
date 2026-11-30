using DCCore.Persistence.Generated;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// La API real (Program.cs, DI, FluentValidation, middleware) corriendo en memoria contra la base de tests.
/// </summary>
internal sealed class ApiFactory(string cadenaTests) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Program.cs exige la connection string al arrancar; en una máquina sin user-secrets sale de acá.
        builder.UseSetting("ConnectionStrings:DefaultConnection", cadenaTests);
        // El log de los tests no se mezcla con el de la API.
        builder.UseSetting("Serilog:WriteTo:1:Args:path", Path.Combine(AppContext.BaseDirectory, "logs", "tests-.log"));

        builder.ConfigureTestServices(services =>
        {
            // En Development los user-secrets traen la base de desarrollo: se reemplaza la configuración del DbContext
            // entera, así ningún request de los tests puede escribir fuera de la base de tests.
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlServer(cadenaTests));
        });
    }
}
