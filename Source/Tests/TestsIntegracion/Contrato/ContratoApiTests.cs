using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Contrato;

/// <summary>
/// Foto del contrato de la API (el swagger.json): rutas, parámetros, requests y DTOs. La UI deserializa el JSON sin
/// validar, así que un campo renombrado la rompe en silencio. Si el contrato cambia, el test falla y deja al lado de la
/// foto aprobada el archivo ContratoApi.recibido.json. Si el cambio fue a propósito: se reemplaza la foto aprobada por la
/// recibida (ver Documentacion/Tests) y se revisa la UI.
/// </summary>
public class ContratoApiTests(ApiFixture api) : PruebaIntegracion(api)
{
    private static readonly JsonSerializerOptions Indentado = new() { WriteIndented = true };

    [Fact]
    public async Task El_contrato_publicado_coincide_con_la_foto_aprobada()
    {
        var (status, texto) = await Api.GetTextoAsync("swagger/v1/swagger.json", Ct);
        status.ShouldBe(HttpStatusCode.OK);

        var carpeta = CarpetaDeEsteArchivo();
        var aprobado = Path.Combine(carpeta, "ContratoApi.aprobado.json");
        var recibido = Path.Combine(carpeta, "ContratoApi.recibido.json");
        var actual = Normalizar(texto);

        if (File.Exists(aprobado) && Normalizar(await File.ReadAllTextAsync(aprobado, Ct)) == actual)
        {
            File.Delete(recibido);
            return;
        }

        await File.WriteAllTextAsync(recibido, actual, Ct);
        Assert.Fail(File.Exists(aprobado)
            ? $"El contrato de la API cambió. Compará {recibido} contra {aprobado}. Si el cambio es correcto, reemplazá el aprobado por el recibido y revisá la UI."
            : $"No hay foto aprobada del contrato. Revisá {recibido} y, si está bien, renombralo a ContratoApi.aprobado.json.");
    }

    // Mismo formato siempre (indentado, saltos de línea \n): la comparación no depende de cómo lo serializó Swashbuckle.
    private static string Normalizar(string json) =>
        JsonNode.Parse(json)!.ToJsonString(Indentado).ReplaceLineEndings("\n") + "\n";

    // La foto vive junto al código del test (en el repo), no en bin/.
    private static string CarpetaDeEsteArchivo([CallerFilePath] string archivo = "") => Path.GetDirectoryName(archivo)!;
}
