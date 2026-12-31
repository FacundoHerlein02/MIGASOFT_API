using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>Consulta de un comprobante con todos sus impuestos y búsqueda paginada.</summary>
public class ConsultaComprobantesTests(ApiFixture api) : PruebaFactura(api)
{
    [Fact]
    public async Task Devuelve_cada_tributo_una_sola_vez_agrupado_por_tipo_y_provincia()
    {
        // Dos artículos y dos pagos: si las tablas hijas se cruzaran, los tributos saldrían multiplicados.
        var id = (await EmitidaAsync(Venta([Vende(PanId), Vende(PanId)], [Efectivo(24_000m), Efectivo(200m)]))).GetProperty("id").GetInt32();
        // Todavía no se calculan percepciones: se cargan a mano para probar cómo se consultan.
        await Api.EjecutarSqlAsync($"""
            DECLARE @tipo int = (SELECT TOP 1 Id FROM TipoTributo WHERE RequiereProvincia = 1 ORDER BY Id);
            INSERT DocumentoTributo(DocumentoId, TipoTributoId, ProvinciaId, Descripcion, BaseImponible, Alicuota, Importe, CreateUserId)
            SELECT TOP 2 {id}, @tipo, Id, Nombre, 20000, 3, 600, {Usuario} FROM Provincia ORDER BY Nombre;
            UPDATE Comprobante SET OtrosTributos = 1200, Total = Total + 1200 WHERE Id = {id};
            """, Ct);

        var comprobante = (await Api.GetAsync($"{RutaComprobantes}/{id}", Ct)).Debe(HttpStatusCode.OK).Data;

        var tributos = comprobante.GetProperty("tributos");
        Importe(tributos, "total").ShouldBe(1_200m);
        var tipo = tributos.GetProperty("detalle").EnumerateArray().Single();
        Importe(tipo, "total").ShouldBe(1_200m);
        tipo.GetProperty("jurisdicciones").EnumerateArray().Select(j => (Importe(j, "base"), Importe(j, "alicuota"), Importe(j, "importe")))
            .ShouldBe([(20_000m, 3m, 600m), (20_000m, 3m, 600m)]);
        tipo.GetProperty("jurisdicciones").EnumerateArray().Select(j => Texto(j, "provincia")).Distinct().Count().ShouldBe(2);
        Importe(comprobante, "total").ShouldBe(25_400m);
        comprobante.GetProperty("renglones").GetArrayLength().ShouldBe(2);
        comprobante.GetProperty("pagos").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task Un_documento_que_no_es_de_un_cliente_no_se_encuentra()
    {
        var ajuste = await CrearDocumentoDeStockAsync();

        foreach (var id in new[] { ajuste, Inexistente })
            (await Api.GetAsync($"{RutaComprobantes}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "FAC_COMPROBANTE_NO_ENCONTRADO");
    }

    [Fact]
    public async Task Busca_por_cliente_tipo_numero_y_fecha_del_mas_nuevo_al_mas_viejo()
    {
        var consumidorFinal = await CrearConsumidorFinalAsync();
        var a1 = (await EmitidaAsync()).GetProperty("id").GetInt32();
        var a2 = (await EmitidaAsync()).GetProperty("id").GetInt32();
        var b1 = (await EmitidaAsync(Venta([Vende(PanId)], [Efectivo(12_100m)], cliente: consumidorFinal))).GetProperty("id").GetInt32();
        var a3 = (await EmitidaAsync()).GetProperty("id").GetInt32();
        await Api.EjecutarSqlAsync($"""
            UPDATE Documento SET Fecha = '2026-01-10' WHERE Id = {a1};
            UPDATE Documento SET Fecha = '2026-01-20' WHERE Id = {b1};
            """, Ct);

        // a2 y a3 son de hoy: a igual fecha, primero la última emitida.
        (await BuscarAsync("")).ShouldBe([a3, a2, b1, a1]);
        (await BuscarAsync($"?clienteId={consumidorFinal}")).ShouldBe([b1]);
        (await BuscarAsync("?tipo=FACTA")).ShouldBe([a3, a2, a1]);
        (await BuscarAsync("?numero=1")).ShouldBe([b1, a1]);
        (await BuscarAsync("?tipo=FACTB&numero=2")).ShouldBeEmpty();
        // Los dos extremos entran.
        (await BuscarAsync("?desde=2026-01-10&hasta=2026-01-20")).ShouldBe([b1, a1]);
        (await BuscarAsync("?desde=2026-01-11&hasta=2026-01-19")).ShouldBeEmpty();
        (await BuscarAsync("?pagina=2&tamanio=3")).ShouldBe([a1]);
    }

    [Fact]
    public async Task La_busqueda_trae_los_totales()
    {
        await EmitidaAsync();

        var pagina = (await Api.GetAsync(RutaComprobantes, Ct)).Debe(HttpStatusCode.OK).Data;

        pagina.GetProperty("total").GetInt32().ShouldBe(1);
        var fila = pagina.GetProperty("items").EnumerateArray().Single();
        (Texto(fila, "letra"), fila.GetProperty("puntoVenta").GetInt32(), fila.GetProperty("numero").GetInt64(), Texto(fila, "cliente"),
            Texto(fila, "receptorNombre"), Texto(fila, "condicionVenta"), Importe(fila, "iva"), Importe(fila, "otrosTributos"), Importe(fila, "total"))
            .ShouldBe(("A", 1, 1L, RazonSocial("C01"), RazonSocial("C01"), "Contado", 2_100m, 0m, 12_100m));
    }

    [Theory]
    [InlineData("?pagina=0")]
    [InlineData("?tamanio=201")]
    [InlineData("?desde=2026-02-01&hasta=2026-01-01")]
    public async Task Paginas_y_rangos_invalidos_devuelven_400(string filtro) =>
        (await Api.GetAsync(RutaComprobantes + filtro, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");

    private async Task<int[]> BuscarAsync(string filtro) =>
        [.. (await Api.GetAsync(RutaComprobantes + filtro, Ct)).Debe(HttpStatusCode.OK).Data.GetProperty("items")
            .EnumerateArray().Select(c => c.GetProperty("id").GetInt32())];
}
