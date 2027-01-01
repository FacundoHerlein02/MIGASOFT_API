using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// La venta a cuenta corriente de punta a punta. El ejemplo de siempre: 10 panes son $121.000 con IVA; con $21.000 de anticipo
/// se financian $100.000 en 3 cuotas al 10 %, así que se deben $110.000.
/// </summary>
public class VentaCuentaCorrienteTests(ApiFixture api) : PruebaFactura(api)
{
    private const string RutaCuentas = "MIGASOFT/cuentas-corrientes";

    private int _plan3Id;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _plan3Id = (await Api.PostAsync("MIGASOFT/planes-financiacion",
            new { descripcion = "Propio 3 cuotas", cantidadCuotas = 3, coeficiente = 1.10m }, Ct)).Debe(HttpStatusCode.Created).Id;
    }

    private async Task<int> CrearCuentaAsync(decimal? limite, int? titular = null, int? moneda = null) =>
        (await Api.PostAsync(RutaCuentas, new { clienteId = titular ?? ClienteId, monedaId = moneda ?? Catalogos.PesosId, limiteCredito = limite }, Ct))
            .Debe(HttpStatusCode.Created).Id;

    private async Task<RespuestaApi> AutorizarAsync(int cuentaId, int clienteId) =>
        (await Api.PostAsync($"{RutaCuentas}/{cuentaId}/autorizados", new { clienteId }, Ct)).Debe(HttpStatusCode.Created);

    private object Financiada(int cuentaId, int? cliente = null, Guid? clave = null, decimal anticipo = 21_000m, int cuotas = 3, int? condicion = null) =>
        Venta([Vende(PanId, 10)], anticipo > 0 ? [Efectivo(anticipo)] : [], condicion ?? CuentaCorriente, cliente, clave,
            cuentaCorriente: new { cuentaCorrienteId = cuentaId, importe = 121_000m - anticipo, cantidadCuotas = cuotas });

    private async Task<(decimal Deuda, decimal? Disponible)> SaldoAsync(int cuentaId)
    {
        var cuenta = (await Api.GetAsync($"{RutaCuentas}/{cuentaId}", Ct)).Debe(HttpStatusCode.OK).Data;
        var disponible = cuenta.GetProperty("disponible");
        return (Importe(cuenta, "deuda"), disponible.ValueKind == JsonValueKind.Null ? null : disponible.GetDecimal());
    }

    /// <summary>Nada de la venta rechazada, tampoco cuotas.</summary>
    private async Task NadaVendidoAsync()
    {
        await NadaEmitidoAsync();
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ComprobanteVencimiento", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Con_anticipo_y_cuotas_factura_el_interes_aparte_y_deja_la_deuda_en_la_cuenta()
    {
        var cuenta = await CrearCuentaAsync(limite: 200_000m);

        var respuesta = (await EmitirAsync(Financiada(cuenta))).Debe(HttpStatusCode.Created);

        var factura = respuesta.Data;
        (Importe(factura, "total"), Texto(factura, "condicionVenta")).ShouldBe((131_000m, "Cuenta Corriente"));
        var renglones = factura.GetProperty("renglones").EnumerateArray().ToList();
        renglones.Select(r => (Texto(r, "tipo"), Texto(r, "descripcion"), Importe(r, "neto") + Importe(r, "iva")))
            .ShouldBe([("A", "Pan francés", 121_000m), ("I", "Interés Propio 3 cuotas", 10_000m)]);
        factura.GetProperty("pagos").EnumerateArray().Select(p => Importe(p, "importe")).ShouldBe([21_000m]);

        var deuda = factura.GetProperty("cuentaCorriente");
        (deuda.GetProperty("cuentaCorrienteId").GetInt32(), Texto(deuda, "titular"), Texto(deuda, "plan"), Importe(deuda, "total"))
            .ShouldBe((cuenta, RazonSocial("C01"), "Propio 3 cuotas", 110_000m));
        var fecha = DateOnly.Parse(Texto(factura, "fecha")!);
        deuda.GetProperty("cuotas").EnumerateArray()
            .Select(c => (c.GetProperty("numero").GetInt32(), DateOnly.Parse(Texto(c, "fechaVencimiento")!), Importe(c, "importe")))
            .ShouldBe([(1, fecha.AddMonths(1), 36_666.66m), (2, fecha.AddMonths(2), 36_666.66m), (3, fecha.AddMonths(3), 36_666.68m)]);

        // Lo que quedó en la base: qué plan se usó y quién cargó las cuotas.
        (await Api.EscalarAsync<string>($"SELECT CONCAT(PlanFinanciacionId, '/', CantidadCuotas) FROM Comprobante WHERE Id = {respuesta.Id}", Ct))
            .ShouldBe($"{_plan3Id}/3");
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ComprobanteVencimiento WHERE ComprobanteId = {respuesta.Id} AND CreateUserId = {Operador}", Ct))
            .ShouldBe(3);
        (await SaldoAsync(cuenta)).ShouldBe((110_000m, 90_000m));
        (await StockAsync(PanId)).ShouldBe(90m);
        (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data.GetRawText().ShouldBe(factura.GetRawText());
    }

    [Fact]
    public async Task Sin_anticipo_y_en_una_cuota_sin_interes_se_debe_el_total()
    {
        var cuenta = await CrearCuentaAsync(limite: null);

        // El plan propio de 1 cuota viene sembrado, sin interés.
        var factura = await EmitidaAsync(Financiada(cuenta, anticipo: 0, cuotas: 1));

        Importe(factura, "total").ShouldBe(121_000m);
        factura.GetProperty("pagos").GetArrayLength().ShouldBe(0);
        factura.GetProperty("renglones").EnumerateArray().Select(r => Texto(r, "tipo")).ShouldBe(["A"]);
        factura.GetProperty("cuentaCorriente").GetProperty("cuotas").EnumerateArray().Select(c => Importe(c, "importe")).ShouldBe([121_000m]);
        (await SaldoAsync(cuenta)).ShouldBe((121_000m, null));
    }

    [Fact]
    public async Task Un_anticipo_en_cuotas_con_tarjeta_lleva_su_interes_y_no_suma_a_la_deuda()
    {
        var cuenta = await CrearCuentaAsync(limite: null);

        var factura = await EmitidaAsync(Venta([Vende(PanId, 10)], [Credito(21_000m, Plan3Id)], CuentaCorriente,
            cuentaCorriente: new { cuentaCorrienteId = cuenta, importe = 100_000m, cantidadCuotas = 3 }));

        factura.GetProperty("renglones").EnumerateArray()
            .Select(r => (Texto(r, "tipo"), Texto(r, "descripcion"), Importe(r, "neto") + Importe(r, "iva")))
            .ShouldBe([("A", "Pan francés", 121_000m), ("I", "Interés Visa 3 cuotas", 3_150m), ("I", "Interés Propio 3 cuotas", 10_000m)]);
        Importe(factura, "total").ShouldBe(134_150m);
        (await SaldoAsync(cuenta)).Deuda.ShouldBe(110_000m);
    }

    [Fact]
    public async Task El_limite_cuenta_el_interes_y_se_puede_llegar_justo()
    {
        var justa = await CrearCuentaAsync(limite: 110_000m);
        var otro = await CrearClienteAsync("C02", "3071234568");
        var corta = await CrearCuentaAsync(limite: 109_999.99m, titular: otro);

        var rechazo = (await EmitirAsync(Financiada(corta, otro))).Debe(ReglaDeNegocio, "CCT_LIMITE_SUPERADO");
        rechazo.Cuerpo.GetProperty("message").GetString()!.ShouldContain("por $0,01. Disponible: $109.999,99");
        await NadaVendidoAsync();

        (await EmitirAsync(Financiada(justa))).Debe(HttpStatusCode.Created);
        (await SaldoAsync(justa)).ShouldBe((110_000m, 0m));
    }

    [Fact]
    public async Task Un_autorizado_compra_a_su_nombre_y_su_deuda_gasta_el_limite_del_titular()
    {
        var cuenta = await CrearCuentaAsync(limite: 200_000m);
        var autorizado = await CrearClienteAsync("A01", "3071234568");
        await AutorizarAsync(cuenta, autorizado);

        var factura = await EmitidaAsync(Financiada(cuenta, autorizado));

        factura.GetProperty("clienteId").GetInt32().ShouldBe(autorizado);
        Texto(factura.GetProperty("receptor"), "nombre").ShouldBe(RazonSocial("A01"));
        Texto(factura.GetProperty("cuentaCorriente"), "titular").ShouldBe(RazonSocial("C01"));
        (await SaldoAsync(cuenta)).ShouldBe((110_000m, 90_000m));

        // Al titular le quedan $90.000: lo que debe el autorizado también cuenta.
        (await EmitirAsync(Financiada(cuenta))).Debe(ReglaDeNegocio, "CCT_LIMITE_SUPERADO")
            .Cuerpo.GetProperty("message").GetString()!.ShouldContain("por $20.000,00. Disponible: $90.000,00");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(1);
    }

    [Theory]
    [InlineData("nunca autorizado")]
    [InlineData("suspendido")]
    [InlineData("desvinculado")]
    public async Task Quien_no_es_titular_ni_autorizado_activo_no_compra(string caso)
    {
        var cuenta = await CrearCuentaAsync(limite: null);
        var otro = await CrearClienteAsync("A01", "3071234568");
        if (caso != "nunca autorizado")
        {
            var autorizado = await AutorizarAsync(cuenta, otro);
            var ruta = $"{RutaCuentas}/{cuenta}/autorizados/{autorizado.Id}";
            (caso == "suspendido"
                ? await Api.PutAsync(ruta, new { rowVersion = autorizado.RowVersion, activo = false }, Ct)
                : await Api.DeleteAsync($"{ruta}?rowVersion={Uri.EscapeDataString(autorizado.RowVersion)}", Ct)).Debe(HttpStatusCode.OK);
        }

        (await EmitirAsync(Financiada(cuenta, otro))).Debe(ReglaDeNegocio, "CCT_COMPRADOR_NO_AUTORIZADO");
        await NadaVendidoAsync();
    }

    [Fact]
    public async Task La_cuenta_tiene_que_existir_estar_activa_y_ser_en_pesos()
    {
        (await EmitirAsync(Financiada(Inexistente))).Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE");

        var dolares = await CrearCuentaAsync(limite: null, moneda: Catalogos.DolaresId);
        (await EmitirAsync(Financiada(dolares))).Debe(ReglaDeNegocio, "CCT_CUENTA_DE_OTRA_MONEDA");

        var pesos = await CrearCuentaAsync(limite: null);
        await Api.EjecutarSqlAsync($"UPDATE ClienteCuentaCorriente SET Activo = 0 WHERE Id = {pesos}", Ct);
        (await EmitirAsync(Financiada(pesos))).Debe(ReglaDeNegocio, "CCT_CUENTA_INACTIVA");

        (await Api.DeleteAsync($"{RutaCuentas}/{pesos}?rowVersion={Uri.EscapeDataString(await VersionAsync("ClienteCuentaCorriente", pesos))}", Ct))
            .Debe(HttpStatusCode.OK);
        (await EmitirAsync(Financiada(pesos))).Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE");
        await NadaVendidoAsync();
    }

    [Fact]
    public async Task La_condicion_la_cuenta_y_el_plan_tienen_que_corresponder()
    {
        var cuenta = await CrearCuentaAsync(limite: null);

        (await EmitirAsync(Venta([Vende(PanId)], [Efectivo(12_100m)], CuentaCorriente))).Debe(ReglaDeNegocio, "FAC_CUENTA_CORRIENTE_REQUERIDA");
        (await EmitirAsync(Financiada(cuenta, condicion: Contado))).Debe(ReglaDeNegocio, "FAC_CUENTA_CORRIENTE_NO_CORRESPONDE");
        (await EmitirAsync(Financiada(cuenta, cuotas: 6))).Debe(ReglaDeNegocio, "FAC_PLAN_PROPIO_INEXISTENTE");

        await Api.EjecutarSqlAsync($"UPDATE PlanFinanciacion SET Activo = 0 WHERE Id = {_plan3Id}", Ct);
        (await EmitirAsync(Financiada(cuenta))).Debe(ReglaDeNegocio, "FAC_PLAN_PROPIO_INEXISTENTE");
        await NadaVendidoAsync();
    }

    [Fact]
    public async Task Sin_stock_no_queda_ni_la_factura_ni_la_deuda()
    {
        var cuenta = await CrearCuentaAsync(limite: null);
        await Api.EjecutarSqlAsync("UPDATE ArticuloStock SET Stock = 9", Ct);

        (await EmitirAsync(Financiada(cuenta))).Debe(ReglaDeNegocio, "ART_STOCK_INSUFICIENTE");

        (await SaldoAsync(cuenta)).Deuda.ShouldBe(0m);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Repetir_el_pedido_devuelve_la_misma_factura_y_con_otra_financiacion_se_rechaza()
    {
        var cuenta = await CrearCuentaAsync(limite: 110_000m);
        var clave = Guid.NewGuid();
        var primera = await EmitidaAsync(Financiada(cuenta, clave: clave));

        // El límite ya está consumido: repetir no vuelve a controlarlo.
        (await EmitidaAsync(Financiada(cuenta, clave: clave))).GetRawText().ShouldBe(primera.GetRawText());

        (await EmitirAsync(Financiada(cuenta, clave: clave, cuotas: 1))).Debe(HttpStatusCode.Conflict, "FAC_CLAVE_EMISION_EN_USO");
        (await EmitirAsync(Financiada(cuenta + 1, clave: clave))).Debe(HttpStatusCode.Conflict, "FAC_CLAVE_EMISION_EN_USO");
        (await SaldoAsync(cuenta)).Deuda.ShouldBe(110_000m);
    }

    [Fact]
    public async Task El_mismo_pedido_varias_veces_a_la_vez_emite_una_sola_factura_aunque_el_limite_alcance_para_una()
    {
        var cuenta = await CrearCuentaAsync(limite: 110_000m);
        var venta = Financiada(cuenta);
        await TokenOperadorAsync();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => EmitirAsync(venta)));

        respuestas.Select(r => r.Debe(HttpStatusCode.Created).Id).Distinct().ShouldHaveSingleItem();
        (await SaldoAsync(cuenta)).Deuda.ShouldBe(110_000m);
    }

    [Fact]
    public async Task Ventas_distintas_a_la_vez_no_pasan_el_limite_entre_todas()
    {
        // Alcanza para dos de $110.000.
        var cuenta = await CrearCuentaAsync(limite: 220_000m);
        await TokenOperadorAsync();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => EmitirAsync(Financiada(cuenta))));

        respuestas.Count(r => r.Status == HttpStatusCode.Created).ShouldBe(2);
        respuestas.Where(r => r.Status != HttpStatusCode.Created).SelectMany(r => r.Debe(ReglaDeNegocio).Codigos).Distinct()
            .ShouldBe(["CCT_LIMITE_SUPERADO"]);
        (await SaldoAsync(cuenta)).ShouldBe((220_000m, 0m));
        (await Api.EscalarAsync<long>("SELECT UltimoNumero FROM SecuenciaNumerica", Ct)).ShouldBe(2L);
    }
}
