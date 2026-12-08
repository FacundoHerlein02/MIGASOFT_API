using System.Net;
using Microsoft.Data.SqlClient;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// El health check (GET /health) para el monitoreo: responde sin token, dice si la API llega a la base y no muestra
/// nada más (ni el error, ni el servidor, ni la base).
/// </summary>
public class SaludTests(ApiFixture api) : PruebaIntegracion(api)
{
    private const string RutaSalud = "health";

    [Fact]
    public async Task Sin_token_responde_200_si_la_base_responde()
    {
        await using var factory = new ApiFactory(Api.Cadena);

        using var respuesta = await factory.CreateClient().GetAsync(RutaSalud, Ct);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await respuesta.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Si_la_base_no_responde_da_503_sin_el_detalle_del_error()
    {
        var sinBase = new SqlConnectionStringBuilder(Api.Cadena) { InitialCatalog = "MIGASOFT_NoExiste_Tests" }.ConnectionString;
        await using var factory = new ApiFactory(sinBase);

        using var respuesta = await factory.CreateClient().GetAsync(RutaSalud, Ct);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await respuesta.Content.ReadAsStringAsync(Ct)).ShouldBe("Unhealthy");
    }
}
