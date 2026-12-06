using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// Ajustes de stock: numeración automática por tipo, kardex y stock en una transacción, stock negativo prohibido
/// y validaciones de tipo, sucursal y artículos.
/// </summary>
public class AjusteStockTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Un_ingreso_crea_el_documento_numerado_el_kardex_y_el_stock()
    {
        var pan = await CrearArticuloAsync("PAN01");

        var respuesta = (await AjusteAsync(AjusteIngresoId, [Linea(pan, 2.5m)], observaciones: "Inventario inicial"))
            .Debe(HttpStatusCode.Created);

        var movimiento = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        movimiento.GetProperty("tipoCodigo").GetString().ShouldBe("AJI");
        movimiento.GetProperty("impacto").GetString().ShouldBe("S");
        movimiento.GetProperty("prefijo").GetString().ShouldBe("0001");
        movimiento.GetProperty("numero").GetInt64().ShouldBe(1);
        movimiento.GetProperty("observaciones").GetString().ShouldBe("Inventario inicial");
        var linea = movimiento.GetProperty("lineas")[0];
        linea.GetProperty("articuloCodigo").GetString().ShouldBe("PAN01");
        linea.GetProperty("unidadMedidaSimbolo").GetString().ShouldBe("KG");
        linea.GetProperty("cantidad").GetDecimal().ShouldBe(2.5m);

        (await StockAsync(pan)).ShouldBe(2.5m);
        // El kardex congela el impacto, y la fecha del documento es el día del movimiento.
        (await Api.EscalarAsync<string>($"""
            SELECT CONCAT(k.Impacto, ':', k.DocumentoLinea, ':', CAST(k.Cantidad AS decimal(18,2)), ':',
                          CASE WHEN d.Fecha = CAST(k.FechaMovimiento AS date) THEN 'mismo dia' ELSE 'otro dia' END)
            FROM ArticuloKardex k JOIN Documento d ON d.Id = k.DocumentoId WHERE d.Id = {respuesta.Id}
            """, Ct)).ShouldBe("S:1:2.50:mismo dia");
    }

    [Fact]
    public async Task Cada_tipo_lleva_su_propio_contador_con_el_prefijo_de_la_sucursal()
    {
        var pan = await CrearArticuloAsync("PAN01");

        var numeros = new List<string>();
        foreach (var tipo in new[] { AjusteIngresoId, AjusteIngresoId, MermaId })
        {
            var movimiento = (await AjusteAsync(tipo, [Linea(pan, 1)])).Debe(HttpStatusCode.Created).Data;
            numeros.Add($"{movimiento.GetProperty("tipoCodigo").GetString()} {movimiento.GetProperty("prefijo").GetString()}-{movimiento.GetProperty("numero").GetInt64()}");
        }

        numeros.ShouldBe(["AJI 0001-1", "AJI 0001-2", "MER 0001-1"]);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM SecuenciaNumerica", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task Un_egreso_resta_y_puede_dejar_el_stock_en_cero()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5)])).Debe(HttpStatusCode.Created);

        (await AjusteAsync(AjusteEgresoId, [Linea(pan, 5)])).Debe(HttpStatusCode.Created);

        (await StockAsync(pan)).ShouldBe(0m);
    }

    [Fact]
    public async Task Un_egreso_mayor_al_stock_que_hay_devuelve_422_y_el_stock_no_cambia()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 2)])).Debe(HttpStatusCode.Created);

        (await AjusteAsync(AjusteEgresoId, [Linea(pan, 2.0001m)])).Debe(HttpStatusCode.UnprocessableEntity, "ART_STOCK_INSUFICIENTE");

        (await StockAsync(pan)).ShouldBe(2m);
    }

    [Fact]
    public async Task Sin_stock_suficiente_devuelve_422_y_no_deja_rastro_ni_consume_el_numero()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var miga = await CrearArticuloAsync("MIG01", "Pan de miga");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 5)])).Debe(HttpStatusCode.Created);

        // La primera línea alcanza y la segunda no: se deshace también la primera.
        var respuesta = (await AjusteAsync(MermaId, [Linea(pan, 3), Linea(miga, 1)]))
            .Debe(HttpStatusCode.UnprocessableEntity, "ART_STOCK_INSUFICIENTE");

        respuesta.ToString().ShouldContain("MIG01");
        (await StockAsync(pan)).ShouldBe(5m);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Documento WHERE TipoComprobanteId = {MermaId}", Ct)).ShouldBe(0);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(1);
        (await AjusteAsync(MermaId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created).Data.GetProperty("numero").GetInt64().ShouldBe(1);
    }

    [Fact]
    public async Task Las_lineas_quedan_en_el_orden_en_que_se_cargaron()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var miga = await CrearArticuloAsync("MIG01", "Pan de miga");

        var movimiento = (await AjusteAsync(AjusteIngresoId, [Linea(miga, 2), Linea(pan, 1)])).Debe(HttpStatusCode.Created).Data;

        movimiento.GetProperty("lineas").EnumerateArray()
            .Select(l => $"{l.GetProperty("linea").GetInt16()}:{l.GetProperty("articuloCodigo").GetString()}")
            .ShouldBe(["1:MIG01", "2:PAN01"]);
        (await StockAsync(miga)).ShouldBe(2m);
        (await StockAsync(pan)).ShouldBe(1m);
    }

    [Fact]
    public async Task Una_transferencia_no_se_carga_como_ajuste()
    {
        var pan = await CrearArticuloAsync("PAN01");

        (await AjusteAsync(TransferenciaSalidaId, [Linea(pan, 1)])).Debe(HttpStatusCode.BadRequest, "ART_TIPO_AJUSTE_INVALIDO");
    }

    [Fact]
    public async Task Un_articulo_repetido_y_una_sucursal_inexistente_devuelven_400_juntos()
    {
        var pan = await CrearArticuloAsync("PAN01");

        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1), Linea(pan, 2)], sucursalId: Inexistente))
            .Debe(HttpStatusCode.BadRequest, "ART_ARTICULO_REPETIDO", "ART_REFERENCIA_INEXISTENTE");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_articulo_inactivo_o_que_no_controla_stock_devuelve_422()
    {
        var inactivo = await CrearArticuloAsync("PAN01");
        await Api.EjecutarSqlAsync($"UPDATE Articulo SET Activo = 0 WHERE Id = {inactivo}", Ct);
        var servicio = (await AltaAsync(Alta("ENVIO", tipo: "S", controlaStock: false))).Debe(HttpStatusCode.Created).Id;

        (await AjusteAsync(AjusteIngresoId, [Linea(inactivo, 1), Linea(servicio, 1)]))
            .Debe(HttpStatusCode.UnprocessableEntity, "ART_ARTICULO_INACTIVO", "ART_NO_CONTROLA_STOCK");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00001")]
    public async Task Una_cantidad_en_cero_o_con_mas_de_4_decimales_devuelve_400(string cantidad)
    {
        var pan = await CrearArticuloAsync("PAN01");

        (await AjusteAsync(AjusteIngresoId, [Linea(pan, decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture))]))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
    }

    [Fact]
    public async Task Los_tipos_de_ajuste_son_ingreso_egreso_y_merma()
    {
        var tipos = (await Api.GetAsync("MIGASOFT/movimientos-stock/tipos-ajuste", Ct)).Debe(HttpStatusCode.OK).Data;

        tipos.EnumerateArray().Select(t => $"{t.GetProperty("codigo").GetString()}:{t.GetProperty("impactoStock").GetString()}")
            .ShouldBe(["AJE:R", "AJI:S", "MER:R"]);
    }

    [Fact]
    public async Task Un_movimiento_inexistente_devuelve_404() =>
        (await Api.GetAsync($"MIGASOFT/movimientos-stock/{Inexistente}", Ct)).Debe(HttpStatusCode.NotFound, "ART_MOVIMIENTO_NO_ENCONTRADO");
}
