using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>El mismo pedido dos veces emite una sola factura, y dos ventas a la vez no se pisan.</summary>
public class RepeticionFacturasTests(ApiFixture api) : PruebaFactura(api)
{
    [Fact]
    public async Task Repetir_el_pedido_devuelve_la_misma_factura_aunque_haya_cambiado_el_precio()
    {
        var venta = Venta([Vende(PanId)], [Efectivo(2_100m), Credito(10_000m, Plan3Id)], Tarjeta);
        var primera = await EmitidaAsync(venta);
        await Api.EjecutarSqlAsync($"UPDATE ListaPrecioDetalle SET Precio = 1 WHERE ArticuloId = {PanId}; UPDATE ArticuloStock SET Stock = 0", Ct);

        var segunda = await EmitidaAsync(venta);

        segunda.GetRawText().ShouldBe(primera.GetRawText());
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task La_misma_clave_en_otra_venta_se_rechaza()
    {
        var clave = Guid.NewGuid();
        await EmitidaAsync(Venta([Vende(PanId)], [Efectivo(12_100m)], clave: clave));

        (await EmitirAsync(Venta([Vende(PanId, 2)], [Efectivo(24_200m)], clave: clave)))
            .Debe(HttpStatusCode.Conflict, "FAC_CLAVE_EMISION_EN_USO");
        await NadaEmitidoAsync(documentosPrevios: 1);
    }

    [Fact]
    public async Task La_misma_clave_con_el_precio_corregido_se_rechaza()
    {
        var clave = Guid.NewGuid();
        await EmitidaAsync(Venta([Vende(PanId)], [Efectivo(2_100m), Credito(10_000m, Plan3Id)], Tarjeta, clave: clave));

        (await EmitirAsync(Venta([Vende(PanId, precioUnitario: 15_000m)], [Efectivo(8_150m), Credito(10_000m, Plan3Id)], Tarjeta, clave: clave)))
            .Debe(HttpStatusCode.Conflict, "FAC_CLAVE_EMISION_EN_USO");
        await NadaEmitidoAsync(documentosPrevios: 1);
    }

    [Fact]
    public async Task La_misma_clave_agregando_el_DNI_se_rechaza_y_repetida_igual_no()
    {
        var consumidorFinal = await CrearConsumidorFinalAsync();
        object Compra(Guid clave, object? receptor) =>
            Venta([Vende(PanId)], [Efectivo(12_100m)], cliente: consumidorFinal, clave: clave, receptor: receptor);
        Guid sinDatos = Guid.NewGuid(), conDatos = Guid.NewGuid();
        object ana = new { nombre = "Ana Pérez", dni = "30111222" };

        await EmitidaAsync(Compra(sinDatos, null));
        (await EmitirAsync(Compra(sinDatos, ana))).Debe(HttpStatusCode.Conflict, "FAC_CLAVE_EMISION_EN_USO");

        var primera = await EmitidaAsync(Compra(conDatos, ana));
        (await EmitidaAsync(Compra(conDatos, ana))).GetRawText().ShouldBe(primera.GetRawText());
        await NadaEmitidoAsync(documentosPrevios: 2);
    }

    [Fact]
    public async Task El_mismo_pedido_varias_veces_a_la_vez_emite_una_sola_factura()
    {
        var venta = Venta([Vende(PanId)], [Efectivo(12_100m)]);
        await TokenOperadorAsync();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => EmitirAsync(venta)));

        respuestas.Select(r => r.Debe(HttpStatusCode.Created).Id).Distinct().ShouldHaveSingleItem();
        await NadaEmitidoAsync(documentosPrevios: 1);
    }

    [Fact]
    public async Task Ventas_distintas_a_la_vez_salen_con_numeros_seguidos_y_sin_vender_de_mas()
    {
        await Api.EjecutarSqlAsync("UPDATE ArticuloStock SET Stock = 4", Ct);
        await TokenOperadorAsync();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => EmitirAsync(Venta([Vende(PanId)], [Efectivo(12_100m)]))));

        // Hay para cuatro: las otras dos se rechazan y no dejan un hueco en la numeración.
        respuestas.Where(r => r.Status == HttpStatusCode.Created).Select(r => r.Data.GetProperty("numero").GetInt64()).Order()
            .ShouldBe([1L, 2L, 3L, 4L]);
        respuestas.Where(r => r.Status != HttpStatusCode.Created).SelectMany(r => r.Debe(ReglaDeNegocio).Codigos)
            .ShouldBe(["ART_STOCK_INSUFICIENTE", "ART_STOCK_INSUFICIENTE"]);
        (await StockAsync(PanId)).ShouldBe(0m);
        (await Api.EscalarAsync<long>("SELECT UltimoNumero FROM SecuenciaNumerica", Ct)).ShouldBe(4L);
    }
}
