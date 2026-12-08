using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// El log que escribe la API durante los tests (ApiFactory lo deja en logs/tests-.log, en la carpeta de los tests), para
/// comprobar qué queda escrito. Puede haber más de un archivo por día: otra instancia de ApiFactory encuentra el archivo
/// tomado y abre tests-&lt;fecha&gt;_001.log. Serilog los tiene abiertos.
/// </summary>
internal static class LogTests
{
    /// <summary>
    /// Todo el log reciente. Antes escribe una marca con el logger de la API y exige encontrarla: así un assert de que
    /// algo no está en el log no pasa por leer un archivo vacío o equivocado.
    /// </summary>
    public static async Task<string> LeerAsync(IServiceProvider servicios, CancellationToken ct)
    {
        var marca = $"marca-{Guid.NewGuid()}";
        servicios.GetRequiredService<ILogger<ApiFixture>>().LogWarning("Control del log de tests {Marca}", marca);

        var texto = new StringBuilder();
        foreach (var archivo in new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "logs")).GetFiles("tests-*.log")
                     .Where(a => a.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-1)))
        {
            await using var lectura = new FileStream(
                archivo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var lector = new StreamReader(lectura);
            texto.Append(await lector.ReadToEndAsync(ct));
        }

        var log = texto.ToString();
        log.ShouldContain(marca);
        return log;
    }
}
