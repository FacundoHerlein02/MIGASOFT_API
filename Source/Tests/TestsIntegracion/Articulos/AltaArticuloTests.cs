using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>Alta de artículos: 201 con sus códigos, duplicados, servicio sin stock y referencias vigentes.</summary>
public class AltaArticuloTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Alta_devuelve_201_con_location_y_guarda_todo_normalizado()
    {
        var respuesta = (await AltaAsync(Alta(" PAN01 ", [CodigoBarras(" 7790001 "), CodigoBarras("INT-1", esInterno: true)], tipo: "p")))
            .Debe(HttpStatusCode.Created);

        var guardado = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        guardado.GetProperty("codigo").GetString().ShouldBe("PAN01");
        guardado.GetProperty("articuloTipoId").GetString().ShouldBe("P");
        guardado.GetProperty("unidadMedidaId").GetInt32().ShouldBe(KilogramoId);
        guardado.GetProperty("rowVersion").GetString().ShouldBe(respuesta.RowVersion);
        guardado.GetProperty("codigos").EnumerateArray()
            .Select(c => $"{c.GetProperty("codigo").GetString()}:{c.GetProperty("esInterno").GetBoolean()}")
            .ShouldBe(["7790001:False", "INT-1:True"]);
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM Articulo WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Usuario);
    }

    [Fact]
    public async Task Un_codigo_de_articulo_repetido_devuelve_409()
    {
        await CrearAsync("PAN01");

        (await AltaAsync(Alta("PAN01"))).Debe(HttpStatusCode.Conflict, "ART_CODIGO_DUPLICADO");
    }

    [Fact]
    public async Task Un_codigo_de_barras_de_otro_articulo_devuelve_409_y_no_guarda_nada()
    {
        await CrearAsync("PAN01", CodigoBarras("7790001"));

        (await AltaAsync(Alta("PAN02", [CodigoBarras("7790001")]))).Debe(HttpStatusCode.Conflict, "ART_CODIGO_BARRAS_DUPLICADO");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Articulo", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Un_codigo_de_barras_cargado_dos_veces_devuelve_400() =>
        (await AltaAsync(Alta("PAN01", [CodigoBarras("7790001"), CodigoBarras("7790001")])))
            .Debe(HttpStatusCode.BadRequest, "ART_CODIGO_BARRAS_REPETIDO");

    [Fact]
    public async Task Un_servicio_que_controla_stock_devuelve_422() =>
        (await AltaAsync(Alta("ENVIO", tipo: "S", controlaStock: true)))
            .Debe(HttpStatusCode.UnprocessableEntity, "ART_SERVICIO_CONTROLA_STOCK");

    [Fact]
    public async Task Un_servicio_sin_stock_se_da_de_alta() =>
        (await AltaAsync(Alta("ENVIO", tipo: "S", controlaStock: false))).Debe(HttpStatusCode.Created);

    [Fact]
    public async Task Tipo_unidad_y_alicuota_inexistentes_devuelven_400_con_cada_uno()
    {
        var respuesta = (await AltaAsync(Alta("PAN01", tipo: "X", unidadMedidaId: Inexistente, alicuotaIvaId: Inexistente)))
            .Debe(HttpStatusCode.BadRequest, "ART_REFERENCIA_INEXISTENTE", "ART_REFERENCIA_INEXISTENTE", "ART_REFERENCIA_INEXISTENTE");

        respuesta.ToString().ShouldContain("el tipo de artículo con id X");
    }

    [Fact]
    public async Task Una_unidad_inactiva_no_se_puede_usar() =>
        await ConFilasTemporalesAsync(
            $"INSERT UnidadMedida(Descripcion, Simbolo, Activo, CreateUserId) VALUES ('Tonelada', 'TN', 0, {Usuario});",
            "DELETE UnidadMedida WHERE Simbolo = 'TN';",
            async () =>
            {
                var tonelada = await Api.EscalarAsync<int>("SELECT Id FROM UnidadMedida WHERE Simbolo = 'TN'", Ct);

                (await AltaAsync(Alta("PAN01", unidadMedidaId: tonelada))).Debe(HttpStatusCode.BadRequest, "ART_REFERENCIA_INEXISTENTE");
            });

    [Fact]
    public async Task Un_body_incompleto_devuelve_400_por_campo() =>
        (await AltaAsync(Alta("PAN01", descripcion: "", userId: 0)))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA");
}
