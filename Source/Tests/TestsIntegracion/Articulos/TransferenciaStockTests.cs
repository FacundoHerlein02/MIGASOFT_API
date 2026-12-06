using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// Transferencias entre sucursales: dos documentos enlazados, cada uno con la numeración de su sucursal, el stock de
/// las dos en una transacción y las validaciones de sucursales y artículos.
/// </summary>
public class TransferenciaStockTests(ApiFixture api) : PruebaArticulo(api)
{
    private const string RutaTransferencias = "MIGASOFT/transferencias-stock";

    private static string Numero(JsonElement documento) =>
        $"{documento.GetProperty("tipoCodigo").GetString()} {documento.GetProperty("prefijo").GetString()}-{documento.GetProperty("numero").GetInt64()}";

    [Fact]
    public async Task Emite_la_salida_y_la_entrada_enlazadas_y_mueve_el_stock_de_las_dos_sucursales()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var destino = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 10)])).Debe(HttpStatusCode.Created);

        var respuesta = (await TransferenciaAsync(destino, [Linea(pan, 4)], observaciones: "Reposición"))
            .Debe(HttpStatusCode.Created);

        var salida = respuesta.Data.GetProperty("salida");
        var entrada = respuesta.Data.GetProperty("entrada");
        Numero(salida).ShouldBe("TRS 0001-1");
        Numero(entrada).ShouldBe("TRE 0002-1");
        salida.GetProperty("impacto").GetString().ShouldBe("R");
        entrada.GetProperty("impacto").GetString().ShouldBe("S");
        entrada.GetProperty("sucursalId").GetInt32().ShouldBe(destino);
        entrada.GetProperty("observaciones").GetString().ShouldBe("Reposición");
        entrada.GetProperty("lineas")[0].GetProperty("cantidad").GetDecimal().ShouldBe(4m);

        // El Location apunta a la salida, y la entrada queda enlazada a ella.
        var salidaId = salida.GetProperty("id").GetInt32();
        (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data.GetProperty("id").GetInt32().ShouldBe(salidaId);
        (await Api.EscalarAsync<int>($"SELECT DocumentoOrigenId FROM Documento WHERE Id = {entrada.GetProperty("id").GetInt32()}", Ct))
            .ShouldBe(salidaId);

        (await StockAsync(pan)).ShouldBe(6m);
        (await StockAsync(pan, destino)).ShouldBe(4m);
        (await Api.EscalarAsync<string>($"""
            SELECT STRING_AGG(CONCAT(t.Codigo, ':', k.SucursalId, ':', k.Impacto, ':', CAST(k.Cantidad AS decimal(18,2))), ' | ')
                   WITHIN GROUP (ORDER BY t.Codigo DESC)
            FROM ArticuloKardex k JOIN Documento d ON d.Id = k.DocumentoId JOIN TipoComprobante t ON t.Id = d.TipoComprobanteId
            WHERE t.Codigo IN ('TRS', 'TRE')
            """, Ct)).ShouldBe($"TRS:{Catalogos.SucursalId}:R:4.00 | TRE:{destino}:S:4.00");
    }

    [Fact]
    public async Task Sin_stock_suficiente_en_el_origen_devuelve_422_y_no_deja_rastro_ni_consume_numeros()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var destino = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 3)])).Debe(HttpStatusCode.Created);

        (await TransferenciaAsync(destino, [Linea(pan, 3.5m)])).Debe(HttpStatusCode.UnprocessableEntity, "ART_STOCK_INSUFICIENTE");

        (await StockAsync(pan)).ShouldBe(3m);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ArticuloStock WHERE SucursalId = {destino}", Ct)).ShouldBe(0);
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM Documento WHERE TipoComprobanteId IN ({TransferenciaSalidaId}, {TransferenciaEntradaId})", Ct)).ShouldBe(0);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(1);

        var siguiente = (await TransferenciaAsync(destino, [Linea(pan, 3)])).Debe(HttpStatusCode.Created).Data;
        Numero(siguiente.GetProperty("salida")).ShouldBe("TRS 0001-1");
        Numero(siguiente.GetProperty("entrada")).ShouldBe("TRE 0002-1");
    }

    [Fact]
    public async Task La_vuelta_suma_en_el_origen_original_y_cada_sucursal_sigue_su_propio_contador()
    {
        var pan = await CrearArticuloAsync("PAN01");
        var destino = await CrearSucursalAsync();
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 10)])).Debe(HttpStatusCode.Created);
        (await TransferenciaAsync(destino, [Linea(pan, 4)])).Debe(HttpStatusCode.Created);

        var vuelta = (await TransferenciaAsync(Catalogos.SucursalId, [Linea(pan, 1)], sucursalOrigenId: destino))
            .Debe(HttpStatusCode.Created).Data;

        Numero(vuelta.GetProperty("salida")).ShouldBe("TRS 0002-1");
        Numero(vuelta.GetProperty("entrada")).ShouldBe("TRE 0001-1");
        (await StockAsync(pan)).ShouldBe(7m);
        (await StockAsync(pan, destino)).ShouldBe(3m);
    }

    [Fact]
    public async Task A_la_misma_sucursal_con_un_articulo_repetido_devuelve_400_juntos()
    {
        var pan = await CrearArticuloAsync("PAN01");

        (await TransferenciaAsync(Catalogos.SucursalId, [Linea(pan, 1), Linea(pan, 2)]))
            .Debe(HttpStatusCode.BadRequest, "ART_ARTICULO_REPETIDO", "ART_TRANSFERENCIA_MISMA_SUCURSAL");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Una_sucursal_de_destino_inexistente_devuelve_400()
    {
        var pan = await CrearArticuloAsync("PAN01");

        var respuesta = (await TransferenciaAsync(Inexistente, [Linea(pan, 1)]))
            .Debe(HttpStatusCode.BadRequest, "ART_REFERENCIA_INEXISTENTE");

        respuesta.ToString().ShouldContain("sucursal de destino");
    }

    [Fact]
    public async Task Un_articulo_que_no_controla_stock_devuelve_422()
    {
        var destino = await CrearSucursalAsync();
        var servicio = (await AltaAsync(Alta("ENVIO", tipo: "S", controlaStock: false))).Debe(HttpStatusCode.Created).Id;

        (await TransferenciaAsync(destino, [Linea(servicio, 1)])).Debe(HttpStatusCode.UnprocessableEntity, "ART_NO_CONTROLA_STOCK");
    }

    [Fact]
    public async Task Sin_sucursales_ni_lineas_devuelve_400_de_forma()
    {
        (await Api.PostAsync(RutaTransferencias, new { userId = Usuario, sucursalOrigenId = 0, sucursalDestinoId = 0, lineas = Array.Empty<object>() }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA");
    }
}
