using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Contrato;

/// <summary>
/// El botón Authorize de Swagger: el documento declara el token Bearer como requisito de toda la API y lo quita solo en
/// las acciones anónimas, así la interfaz manda el token pegado en cada pedido y no en el login.
/// </summary>
public class SwaggerAutorizacionTests(ApiFixture api) : PruebaIntegracion(api)
{
    private const string Esquema = "Bearer";

    private async Task<JsonElement> DocumentoAsync()
    {
        var (status, texto) = await Api.GetTextoAsync("swagger/v1/swagger.json", Ct);
        status.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    [Fact]
    public async Task El_documento_declara_el_token_Bearer_y_lo_exige_en_toda_la_API()
    {
        var documento = await DocumentoAsync();

        var esquema = documento.GetProperty("components").GetProperty("securitySchemes").GetProperty(Esquema);
        esquema.GetProperty("type").GetString().ShouldBe("http");
        esquema.GetProperty("scheme").GetString().ShouldBe("bearer");
        esquema.GetProperty("bearerFormat").GetString().ShouldBe("JWT");

        var requisitos = documento.GetProperty("security");
        requisitos.GetArrayLength().ShouldBe(1);
        requisitos[0].EnumerateObject().Select(p => $"{p.Name}:{p.Value.GetArrayLength()}").ShouldBe([$"{Esquema}:0"]);
    }

    [Fact]
    public async Task Solo_el_login_y_la_renovacion_quitan_el_requisito_del_token()
    {
        var documento = await DocumentoAsync();

        var operaciones = documento.GetProperty("paths").EnumerateObject()
            .SelectMany(ruta => ruta.Value.EnumerateObject().Select(metodo => (Clave: $"{metodo.Name.ToUpperInvariant()} {ruta.Name}", Operacion: metodo.Value)))
            .ToList();

        // Control: si no hubiera operaciones, el assert de abajo pasaría vacío.
        operaciones.Count.ShouldBeGreaterThan(40);
        // Las protegidas heredan el requisito global; las anónimas lo anulan con un security vacío y nada más.
        var conRequisitoPropio = operaciones
            .Where(o => o.Operacion.TryGetProperty("security", out _))
            .Select(o => $"{o.Clave} requisitos={o.Operacion.GetProperty("security").GetArrayLength()}")
            .Order(StringComparer.Ordinal);

        conRequisitoPropio.ShouldBe(["POST /MIGASOFT/sesiones requisitos=0", "POST /MIGASOFT/sesiones/renovaciones requisitos=0"]);
    }
}
