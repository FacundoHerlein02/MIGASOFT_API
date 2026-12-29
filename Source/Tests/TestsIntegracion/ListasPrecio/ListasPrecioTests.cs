using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>ABM de listas de precio: código único, moneda fija, una predeterminada por moneda y versión en cada cambio.</summary>
public class ListasPrecioTests(ApiFixture api) : PruebaListaPrecio(api)
{
    private async Task<string?[]> CodigosAsync(string filtro = "") =>
        [.. (await Api.GetAsync(RutaListas + filtro, Ct)).Debe(HttpStatusCode.OK).Data
            .EnumerateArray().Select(l => l.GetProperty("codigo").GetString())];

    private async Task<bool> EsPredeterminadaAsync(int id) => (await ListaAsync(id)).GetProperty("esPredeterminada").GetBoolean();

    [Fact]
    public async Task Alta_guarda_recortada_activa_con_su_autor_y_se_puede_leer()
    {
        var respuesta = (await AltaListaAsync(" MAYO ", descripcion: " Mayorista ")).Debe(HttpStatusCode.Created);

        var lista = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        lista.GetProperty("id").GetInt32().ShouldBe(respuesta.Id);
        lista.GetProperty("codigo").GetString().ShouldBe("MAYO");
        lista.GetProperty("descripcion").GetString().ShouldBe("Mayorista");
        lista.GetProperty("monedaId").GetInt32().ShouldBe(Catalogos.PesosId);
        lista.GetProperty("activo").GetBoolean().ShouldBeTrue();
        lista.GetProperty("esPredeterminada").GetBoolean().ShouldBeFalse();
        lista.GetProperty("rowVersion").GetString().ShouldNotBeNullOrEmpty();
        respuesta.RowVersion.ShouldBe(lista.GetProperty("rowVersion").GetString());
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM ListaPrecio WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_sale_por_codigo_sin_bajas_y_con_inactivas_solo_a_pedido()
    {
        await CrearListaAsync("MINO");
        await CrearListaAsync("GRAL", predeterminada: true);
        (await ModificarListaAsync(await CrearListaAsync("HOT"), activo: false)).Debe(HttpStatusCode.OK);
        (await BajaListaAsync(await CrearListaAsync("AAA"))).Debe(HttpStatusCode.OK);

        (await CodigosAsync()).ShouldBe(["GRAL", "MINO"]);
        (await CodigosAsync("?incluirInactivas=true")).ShouldBe(["GRAL", "HOT", "MINO"]);
    }

    [Fact]
    public async Task El_codigo_no_se_repite_entre_las_vigentes_y_el_de_una_baja_se_reutiliza()
    {
        var mayo = await CrearListaAsync("MAYO");
        var mino = await CrearListaAsync("MINO");

        (await AltaListaAsync("mayo")).Debe(HttpStatusCode.Conflict, "LPR_LISTA_CODIGO_EN_USO");
        (await ModificarListaAsync(mino, codigo: "MAYO")).Debe(HttpStatusCode.Conflict, "LPR_LISTA_CODIGO_EN_USO");
        (await ModificarListaAsync(mayo, codigo: "MAYO", descripcion: "Otra")).Debe(HttpStatusCode.OK);

        (await BajaListaAsync(mayo)).Debe(HttpStatusCode.OK);
        (await AltaListaAsync("MAYO")).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Alta_con_una_moneda_inexistente_o_datos_mal_formados_devuelve_400()
    {
        (await AltaListaAsync("X", monedaId: Inexistente)).Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE");
        (await AltaListaAsync("")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AltaListaAsync(new string('A', 11))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AltaListaAsync("X", descripcion: new string('A', 51))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ListaPrecio", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Marcar_otra_como_predeterminada_le_saca_la_marca_a_la_anterior_solo_en_su_moneda()
    {
        var pesos = await CrearListaAsync("GRAL", predeterminada: true);
        var dolares = await CrearListaAsync("GUSD", Catalogos.DolaresId, predeterminada: true);

        var nueva = await CrearListaAsync("NUEVA", predeterminada: true);
        (await EsPredeterminadaAsync(pesos)).ShouldBeFalse();
        (await EsPredeterminadaAsync(nueva)).ShouldBeTrue();
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM ListaPrecio WHERE Id = {pesos}", Ct)).ShouldBe(Operador);

        (await ModificarListaAsync(pesos, predeterminada: true)).Debe(HttpStatusCode.OK);
        (await EsPredeterminadaAsync(pesos)).ShouldBeTrue();
        (await EsPredeterminadaAsync(nueva)).ShouldBeFalse();
        (await EsPredeterminadaAsync(dolares)).ShouldBeTrue();
    }

    [Fact]
    public async Task Si_la_modificacion_falla_la_predeterminada_anterior_conserva_la_marca()
    {
        var general = await CrearListaAsync("GRAL", predeterminada: true);
        var mayo = await CrearListaAsync("MAYO");
        var vieja = (await ListaAsync(mayo)).GetProperty("rowVersion").GetString();
        (await ModificarListaAsync(mayo, descripcion: "Cambiada")).Debe(HttpStatusCode.OK);

        (await ModificarListaAsync(mayo, predeterminada: true, rowVersion: vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        (await EsPredeterminadaAsync(general)).ShouldBeTrue();
        (await EsPredeterminadaAsync(mayo)).ShouldBeFalse();
    }

    [Fact]
    public async Task Varias_predeterminadas_a_la_vez_dejan_una_sola_y_ninguna_termina_en_500()
    {
        await TokenOperadorAsync();  // antes de la carrera: el primer pedido de cada test prepara el token

        var altas = await Task.WhenAll(Enumerable.Range(1, 6).Select(i => AltaListaAsync($"L{i}", predeterminada: true)));

        foreach (var alta in altas.Where(a => a.Status != HttpStatusCode.Created))
            alta.Debe(HttpStatusCode.Conflict, "LPR_PREDETERMINADA_EN_USO");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ListaPrecio WHERE EsPredeterminada = 1", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task La_predeterminada_no_se_desactiva_ni_se_da_de_baja_hasta_sacarle_la_marca()
    {
        var general = await CrearListaAsync("GRAL", predeterminada: true);

        (await ModificarListaAsync(general, activo: false)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_PREDETERMINADA_INACTIVA");
        (await BajaListaAsync(general)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_PREDETERMINADA_CON_BAJA");
        (await ListaAsync(general)).GetProperty("activo").GetBoolean().ShouldBeTrue();

        (await ModificarListaAsync(general, activo: false, predeterminada: false)).Debe(HttpStatusCode.OK);
        (await BajaListaAsync(general)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Modificar_exige_la_version_actual_y_todos_los_datos()
    {
        var id = await CrearListaAsync("MAYO");
        var version = (await ListaAsync(id)).GetProperty("rowVersion").GetString();

        var sinDatos = (await Api.PutAsync($"{RutaListas}/{id}", new { rowVersion = version, codigo = "MAYO", descripcion = "X" }, Ct))
            .Debe(HttpStatusCode.BadRequest);
        sinDatos.Codigos.ShouldBe(["GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA"]);  // activo y esPredeterminada
        (await Api.PutAsync($"{RutaListas}/{id}", new { codigo = "MAYO", descripcion = "X", activo = true, esPredeterminada = false }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        var modificada = (await ModificarListaAsync(id, codigo: " MAY2 ", descripcion: " Mayorista 2 ", activo: false)).Debe(HttpStatusCode.OK);
        modificada.RowVersion.ShouldNotBe(version);
        modificada.Data.GetProperty("codigo").GetString().ShouldBe("MAY2");
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM ListaPrecio WHERE Id = {id} AND Descripcion = 'Mayorista 2' AND Activo = 0 AND UpdatedUserId = {Operador}", Ct)).ShouldBe(1);

        (await ModificarListaAsync(id, descripcion: "Pisada", rowVersion: version)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await ListaAsync(id)).GetProperty("descripcion").GetString().ShouldBe("Mayorista 2");
    }

    [Fact]
    public async Task Baja_exige_la_version_y_no_se_permite_con_clientes_que_la_tienen()
    {
        var id = await CrearListaAsync("MAYO");
        var vieja = (await ListaAsync(id)).GetProperty("rowVersion").GetString();
        (await ModificarListaAsync(id, descripcion: "Otra")).Debe(HttpStatusCode.OK);
        var cliente = await CrearClienteAsync("C1", "2012345678");
        (await AsignarAsync(cliente, id)).Debe(HttpStatusCode.Created);

        (await Api.DeleteAsync($"{RutaListas}/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");
        (await BajaListaAsync(id)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_CON_CLIENTES");

        // Un cliente dado de baja no la retiene.
        await BorrarClienteEnLaBaseAsync(cliente);
        (await BajaListaAsync(id, vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await BajaListaAsync(id)).Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>($"SELECT DeletedUserId FROM ListaPrecio WHERE Id = {id} AND IsDeleted = 1", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Una_lista_inexistente_o_dada_de_baja_devuelve_404()
    {
        var borrada = await CrearListaAsync("X");
        (await BajaListaAsync(borrada)).Debe(HttpStatusCode.OK);

        foreach (var id in new[] { borrada, Inexistente })
        {
            (await Api.GetAsync($"{RutaListas}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "LPR_LISTA_NO_ENCONTRADA");
            (await Api.PutAsync($"{RutaListas}/{id}",
                new { rowVersion = "AAAAAAAAB9E=", codigo = "Y", descripcion = "Y", activo = true, esPredeterminada = false }, Ct))
                .Debe(HttpStatusCode.NotFound, "LPR_LISTA_NO_ENCONTRADA");
            (await BajaListaAsync(id, "AAAAAAAAB9E=")).Debe(HttpStatusCode.NotFound, "LPR_LISTA_NO_ENCONTRADA");
        }
    }
}
