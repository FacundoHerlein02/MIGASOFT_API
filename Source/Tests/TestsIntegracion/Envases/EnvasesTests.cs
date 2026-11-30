using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>ABM de envases (con RowVersion) y tipos de movimiento del kardex.</summary>
public class EnvasesTests(ApiFixture api) : PruebaEnvase(api)
{
    private const string Ruta = "MIGASOFT/envases";

    [Fact]
    public async Task Alta_devuelve_201_con_id_y_version_y_se_puede_leer()
    {
        var alta = (await Api.PostAsync(Ruta, new { userId = Usuario, codigo = "C12", descripcion = "Cajón 12" }, Ct))
            .Debe(HttpStatusCode.Created);

        alta.RowVersion.ShouldNotBeNullOrEmpty();
        var leido = (await Api.GetAsync($"{Ruta}/{alta.Id}", Ct)).Debe(HttpStatusCode.OK);
        leido.Data.GetProperty("codigo").GetString().ShouldBe("C12");
        leido.RowVersion.ShouldBe(alta.RowVersion);
    }

    [Theory]
    [InlineData("", "Sin código")]
    [InlineData("CODIGOLARGO", "Código de más de 5")]
    [InlineData("C1", "")]
    public async Task Alta_con_codigo_o_descripcion_invalidos_la_rechaza_FluentValidation(string codigo, string descripcion) =>
        (await Api.PostAsync(Ruta, new { userId = Usuario, codigo, descripcion }, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

    [Fact]
    public async Task Get_de_un_envase_inexistente_devuelve_404() =>
        (await Api.GetAsync($"{Ruta}/{Inexistente}", Ct)).Debe(HttpStatusCode.NotFound, "ENV_NO_ENCONTRADO");

    [Fact]
    public async Task Modificacion_con_la_version_correcta_devuelve_una_version_nueva()
    {
        var actual = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK);

        var modificado = (await Api.PutAsync($"{Ruta}/{EnvaseId}",
            new { userId = Usuario, codigo = "B20", descripcion = "Bidón 20 litros", rowVersion = actual.RowVersion }, Ct)).Debe(HttpStatusCode.OK);

        modificado.Data.GetProperty("descripcion").GetString().ShouldBe("Bidón 20 litros");
        modificado.RowVersion.ShouldNotBe(actual.RowVersion);
    }

    [Fact]
    public async Task Modificacion_con_la_version_vieja_devuelve_409()
    {
        var vieja = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK).RowVersion;
        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { userId = Usuario, codigo = "B20", descripcion = "Primer cambio", rowVersion = vieja }, Ct))
            .Debe(HttpStatusCode.OK);

        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { userId = Usuario, codigo = "B20", descripcion = "No debe quedar", rowVersion = vieja }, Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }

    [Fact]
    public async Task Modificacion_sin_version_devuelve_400() =>
        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { userId = Usuario, codigo = "B20", descripcion = "Sin versión" }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

    [Fact]
    public async Task Listado_y_browse_por_codigo()
    {
        await CrearEnvaseAsync("C12", "Cajón 12");

        (await Api.GetAsync(Ruta, Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(2);
        (await Api.GetAsync($"{Ruta}/buscar?q=C12&limite=10", Ct)).Debe(HttpStatusCode.OK)
            .Data.EnumerateArray().Select(e => e.GetProperty("codigo").GetString()).ShouldBe(["C12"]);
        (await Api.GetAsync($"{Ruta}/buscar?q=C&limite=10", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
    }

    [Fact]
    public async Task Tipos_de_movimiento_por_id_y_todos()
    {
        (await Api.GetAsync("MIGASOFT/envases/tipos-movimiento/E", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetProperty("impacto").GetString().ShouldBe("R");
        (await Api.GetAsync("MIGASOFT/envases/tipos-movimiento/Z", Ct))
            .Debe(HttpStatusCode.NotFound, "ENV_TIPO_MOV_NO_ENCONTRADO");
        (await Api.GetAsync("MIGASOFT/envases/tipos-movimiento", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetArrayLength().ShouldBe(3);
    }
}
