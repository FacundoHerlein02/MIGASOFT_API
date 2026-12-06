using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>Consultas paginadas del stock por sucursal y artículo, y del kardex con sus filtros.</summary>
public class ConsultasStockTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task El_stock_se_pagina_ordenado_por_articulo_y_se_filtra()
    {
        var pan = await CrearArticuloAsync("PAN01", "Pan francés");
        var miga = await CrearArticuloAsync("MIG01", "Pan de miga");
        var fac = await CrearArticuloAsync("FAC01", "Facturas");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1), Linea(miga, 2), Linea(fac, 3.25m)])).Debe(HttpStatusCode.Created);

        var primera = await StockAsync("pagina=1&tamanio=2");
        primera.GetProperty("total").GetInt32().ShouldBe(3);
        Codigos(primera).ShouldBe(["FAC01", "MIG01"]);
        Codigos(await StockAsync("pagina=2&tamanio=2")).ShouldBe(["PAN01"]);

        var soloFacturas = (await StockAsync($"articuloId={fac}")).GetProperty("items")[0];
        soloFacturas.GetProperty("stock").GetDecimal().ShouldBe(3.25m);
        soloFacturas.GetProperty("unidadMedidaSimbolo").GetString().ShouldBe("KG");
        soloFacturas.GetProperty("sucursalId").GetInt32().ShouldBe(Catalogos.SucursalId);

        (await StockAsync($"sucursalId={Inexistente}")).GetProperty("total").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task El_stock_no_muestra_articulos_dados_de_baja()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);
        (await AjusteAsync(AjusteEgresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);
        var detalle = await DetalleAsync(pan);
        (await BorrarAsync(pan, detalle.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);

        (await StockAsync(string.Empty)).GetProperty("total").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task El_kardex_filtra_por_articulo_tipo_y_dias_completos_del_mas_nuevo_al_mas_viejo()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var miga = await CrearArticuloAsync("MIG01", "Pan de miga");
        var ingreso = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5), Linea(miga, 5)])).Debe(HttpStatusCode.Created).Id;
        var egreso = (await AjusteAsync(AjusteEgresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created).Id;
        // Fechas fijas: el ingreso el 1/12 y el egreso en el último segundo del 3/12.
        await Api.EjecutarSqlAsync($"""
            UPDATE ArticuloKardex SET FechaMovimiento = '2026-12-01T10:00:00' WHERE DocumentoId = {ingreso};
            UPDATE ArticuloKardex SET FechaMovimiento = '2026-12-03T23:59:59' WHERE DocumentoId = {egreso};
            """, Ct);

        var delPan = await KardexAsync($"articuloId={pan}");
        delPan.GetProperty("items").EnumerateArray()
            .Select(k => $"{k.GetProperty("tipoCodigo").GetString()} {k.GetProperty("prefijo").GetString()}-{k.GetProperty("numero").GetInt64()} {k.GetProperty("impacto").GetString()} {k.GetProperty("cantidad").GetDecimal():0.####}")
            .ShouldBe(["AJE 0001-1 R 1", "AJI 0001-1 S 5"]);

        (await KardexAsync($"tipoComprobanteId={AjusteEgresoId}")).GetProperty("total").GetInt32().ShouldBe(1);
        (await KardexAsync("desde=2026-12-03&hasta=2026-12-03")).GetProperty("total").GetInt32().ShouldBe(1);
        (await KardexAsync("hasta=2026-12-02")).GetProperty("total").GetInt32().ShouldBe(2);
        (await KardexAsync("desde=2026-12-04")).GetProperty("total").GetInt32().ShouldBe(0);
    }

    [Theory]
    [InlineData("MIGASOFT/articulos/kardex?pagina=0")]
    [InlineData("MIGASOFT/articulos/kardex?tamanio=201")]
    [InlineData("MIGASOFT/articulos/kardex?desde=2026-12-05&hasta=2026-12-04")]
    [InlineData("MIGASOFT/articulos/stock?tamanio=0")]
    public async Task Paginas_invalidas_y_rangos_invertidos_devuelven_400(string url) =>
        (await Api.GetAsync(url, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");

    private async Task<JsonElement> StockAsync(string query) =>
        (await Api.GetAsync($"MIGASOFT/articulos/stock?{query}", Ct)).Debe(HttpStatusCode.OK).Data;

    private async Task<JsonElement> KardexAsync(string query) =>
        (await Api.GetAsync($"MIGASOFT/articulos/kardex?{query}", Ct)).Debe(HttpStatusCode.OK).Data;

    private static IEnumerable<string?> Codigos(JsonElement pagina) =>
        pagina.GetProperty("items").EnumerateArray().Select(s => s.GetProperty("articuloCodigo").GetString());
}
