using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>Listas que tiene un cliente y qué precio paga: la lista elegida primero y, si el artículo no está, la predeterminada.</summary>
public class PreciosClienteTests(ApiFixture api) : PruebaListaPrecio(api)
{
    private int _cliente;
    private int _pan;
    private int _torta;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _cliente = await CrearClienteAsync("C1", "2012345678");
        _pan = await CrearArticuloAsync("PAN01", "Pan francés");
        _torta = await CrearArticuloAsync("TOR01", "Torta");
    }

    private async Task<int> ListaConPrecioAsync(string codigo, int articuloId, decimal precio, bool predeterminada = false, int? monedaId = null)
    {
        var lista = await CrearListaAsync(codigo, monedaId, predeterminada);
        await CargarPrecioAsync(lista, articuloId, precio);
        return lista;
    }

    private async Task<string?[]> ListasAsync(string filtro = "") =>
        [.. (await Api.GetAsync($"MIGASOFT/clientes/{_cliente}/listas-precio{filtro}", Ct)).Debe(HttpStatusCode.OK).Data
            .EnumerateArray().Select(l => l.GetProperty("codigo").GetString())];

    private Task<RespuestaApi> PreciosAsync(int[] articulos, int? listaId = null, int? monedaId = null, int? clienteId = null) =>
        Api.GetAsync($"MIGASOFT/clientes/{clienteId ?? _cliente}/precios?monedaId={monedaId ?? Catalogos.PesosId}"
            + string.Concat(articulos.Select(a => $"&articuloId={a}"))
            + (listaId is null ? "" : $"&listaPrecioId={listaId}"), Ct);

    private static void DebeSer(JsonElement precio, int articuloId, decimal valor, int listaId, bool predeterminada)
    {
        precio.GetProperty("articuloId").GetInt32().ShouldBe(articuloId);
        precio.GetProperty("precio").GetDecimal().ShouldBe(valor);
        precio.GetProperty("listaPrecioId").GetInt32().ShouldBe(listaId);
        precio.GetProperty("esPredeterminada").GetBoolean().ShouldBe(predeterminada);
    }

    [Fact]
    public async Task Un_cliente_puede_tener_varias_listas_y_quitarle_una_no_toca_las_demas()
    {
        var mayo = await CrearListaAsync("MAYO");
        var hot = await CrearListaAsync("HOT");

        (await AsignarAsync(_cliente, mayo)).Debe(HttpStatusCode.Created).RutaCreada.ShouldBe($"MIGASOFT/clientes/{_cliente}/listas-precio");
        (await AsignarAsync(_cliente, hot)).Debe(HttpStatusCode.Created);
        (await AsignarAsync(_cliente, hot)).Debe(HttpStatusCode.Conflict, "LPR_LISTA_YA_ASIGNADA");
        (await ListasAsync()).ShouldBe(["HOT", "MAYO"]);

        (await Api.DeleteAsync($"MIGASOFT/clientes/{_cliente}/listas-precio/{hot}", Ct)).Debe(HttpStatusCode.OK);
        (await Api.DeleteAsync($"MIGASOFT/clientes/{_cliente}/listas-precio/{hot}", Ct)).Debe(HttpStatusCode.NotFound, "LPR_LISTA_NO_ASIGNADA");
        (await ListasAsync()).ShouldBe(["MAYO"]);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteListaPrecio WHERE DeletedUserId = {Operador} AND CreateUserId = {Operador}", Ct)).ShouldBe(1);

        (await AsignarAsync(_cliente, hot)).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Solo_se_asignan_listas_activas_a_clientes_que_existen()
    {
        var inactiva = await CrearListaAsync("VIEJA");
        (await ModificarListaAsync(inactiva, activo: false)).Debe(HttpStatusCode.OK);

        (await AsignarAsync(_cliente, inactiva)).Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE");
        (await AsignarAsync(_cliente, Inexistente)).Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE");
        (await AsignarAsync(Inexistente, await CrearListaAsync("OK"))).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
        (await Api.GetAsync($"MIGASOFT/clientes/{Inexistente}/listas-precio", Ct)).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteListaPrecio", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Una_lista_desactivada_despues_de_asignarla_deja_de_estar_disponible()
    {
        var general = await ListaConPrecioAsync("GRAL", _pan, 100, predeterminada: true);
        var mayo = await ListaConPrecioAsync("MAYO", _pan, 80);
        (await AsignarAsync(_cliente, mayo)).Debe(HttpStatusCode.Created);
        (await ModificarListaAsync(mayo, activo: false)).Debe(HttpStatusCode.OK);

        (await ListasAsync()).ShouldBeEmpty();
        (await ListasAsync("?incluirInactivas=true")).ShouldBe(["MAYO"]);
        DebeSer((await PreciosAsync([_pan])).Debe(HttpStatusCode.OK).Data[0], _pan, 100, general, predeterminada: true);
        (await PreciosAsync([_pan], mayo)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_NO_DISPONIBLE");
    }

    [Fact]
    public async Task Con_una_sola_lista_se_usa_esa_y_lo_que_no_tiene_sale_de_la_predeterminada()
    {
        var general = await ListaConPrecioAsync("GRAL", _pan, 100, predeterminada: true);
        await CargarPrecioAsync(general, _torta, 500);
        var mayo = await ListaConPrecioAsync("MAYO", _pan, 80.5m);
        (await AsignarAsync(_cliente, mayo)).Debe(HttpStatusCode.Created);

        var precios = (await PreciosAsync([_torta, _pan])).Debe(HttpStatusCode.OK).Data;

        precios.GetArrayLength().ShouldBe(2);
        DebeSer(precios[0], _torta, 500, general, predeterminada: true);
        DebeSer(precios[1], _pan, 80.5m, mayo, predeterminada: false);
    }

    [Fact]
    public async Task Con_varias_listas_hay_que_elegir_una_de_las_suyas()
    {
        var general = await ListaConPrecioAsync("GRAL", _pan, 100, predeterminada: true);
        var mayo = await ListaConPrecioAsync("MAYO", _pan, 80);
        var hot = await ListaConPrecioAsync("HOT", _pan, 60);
        var ajena = await ListaConPrecioAsync("AJENA", _pan, 1);
        (await AsignarAsync(_cliente, mayo)).Debe(HttpStatusCode.Created);
        (await AsignarAsync(_cliente, hot)).Debe(HttpStatusCode.Created);

        (await PreciosAsync([_pan])).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_REQUERIDA");
        DebeSer((await PreciosAsync([_pan], hot)).Debe(HttpStatusCode.OK).Data[0], _pan, 60, hot, predeterminada: false);
        DebeSer((await PreciosAsync([_pan], mayo)).Debe(HttpStatusCode.OK).Data[0], _pan, 80, mayo, predeterminada: false);
        (await PreciosAsync([_pan], ajena)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_NO_DISPONIBLE");
        (await PreciosAsync([_pan], general)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_NO_DISPONIBLE");
    }

    [Fact]
    public async Task Las_listas_de_otra_moneda_no_cuentan()
    {
        var pesos = await ListaConPrecioAsync("MAYO", _pan, 80);
        var dolares = await ListaConPrecioAsync("MUSD", _pan, 2, monedaId: Catalogos.DolaresId);
        await ListaConPrecioAsync("GRAL", _torta, 500, predeterminada: true);
        (await AsignarAsync(_cliente, pesos)).Debe(HttpStatusCode.Created);
        (await AsignarAsync(_cliente, dolares)).Debe(HttpStatusCode.Created);

        DebeSer((await PreciosAsync([_pan])).Debe(HttpStatusCode.OK).Data[0], _pan, 80, pesos, predeterminada: false);
        DebeSer((await PreciosAsync([_pan], monedaId: Catalogos.DolaresId)).Debe(HttpStatusCode.OK).Data[0], _pan, 2, dolares, predeterminada: false);
        (await PreciosAsync([_pan], dolares)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_LISTA_NO_DISPONIBLE");
        // La predeterminada de pesos tampoco cubre una venta en dólares.
        (await PreciosAsync([_torta], monedaId: Catalogos.DolaresId)).Debe(HttpStatusCode.UnprocessableEntity, "LPR_ARTICULO_SIN_PRECIO");
    }

    [Fact]
    public async Task Lo_que_no_esta_en_ninguna_lista_no_se_vende_y_se_informa_articulo_por_articulo()
    {
        var alfajor = await CrearArticuloAsync("ALF01", "Alfajor");
        await ListaConPrecioAsync("GRAL", _pan, 100, predeterminada: true);

        var respuesta = (await PreciosAsync([_torta, _pan, alfajor]))
            .Debe(HttpStatusCode.UnprocessableEntity, "LPR_ARTICULO_SIN_PRECIO", "LPR_ARTICULO_SIN_PRECIO");

        respuesta.Cuerpo.GetRawText().ShouldContain("TOR01");
        respuesta.Cuerpo.GetRawText().ShouldContain("ALF01");
        respuesta.Cuerpo.GetRawText().ShouldNotContain("PAN01");
    }

    [Fact]
    public async Task Un_precio_quitado_no_se_usa()
    {
        var general = await ListaConPrecioAsync("GRAL", _pan, 100, predeterminada: true);
        await Api.EjecutarSqlAsync($"UPDATE ListaPrecioDetalle SET IsDeleted = 1 WHERE ListaPrecioId = {general}", Ct);

        (await PreciosAsync([_pan])).Debe(HttpStatusCode.UnprocessableEntity, "LPR_ARTICULO_SIN_PRECIO");
    }

    [Fact]
    public async Task Referencias_inexistentes_o_parametros_invalidos_se_rechazan()
    {
        (await PreciosAsync([_pan], clienteId: Inexistente)).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
        (await PreciosAsync([_pan], monedaId: Inexistente)).Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE");
        (await PreciosAsync([Inexistente])).Debe(HttpStatusCode.BadRequest, "LPR_REFERENCIA_INEXISTENTE");
        (await PreciosAsync([])).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
        (await PreciosAsync([.. Enumerable.Range(1, 201)])).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
    }
}
