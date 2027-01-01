using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>POST MIGASOFT/facturas de punta a punta: importes, letra, pagos, stock y todo lo que no se puede vender.</summary>
public class EmisionFacturasTests(ApiFixture api) : PruebaFactura(api)
{
    [Fact]
    public async Task Contado_aplica_el_descuento_numera_guarda_todo_y_descuenta_el_stock()
    {
        await DescuentoContadoAsync(15);

        var respuesta = (await EmitirAsync(Venta([Vende(PanId)], [Efectivo(10_285m)]))).Debe(HttpStatusCode.Created);

        var factura = respuesta.Data;
        (Texto(factura, "tipoCodigo"), Texto(factura, "letra"), factura.GetProperty("puntoVenta").GetInt32(), factura.GetProperty("numero").GetInt64())
            .ShouldBe(("FACTA", "A", 1, 1L));
        (Importe(factura, "subTotal"), Importe(factura, "descuento"), Importe(factura, "netoGravado"), Importe(factura, "total"))
            .ShouldBe((10_000m, 1_500m, 8_500m, 10_285m));
        factura.GetProperty("iva").GetRawText().ShouldBe(JsonSerializer.Serialize(
            new { total = 1785.00m, detalle = new[] { new { alicuota = 21.00m, @base = 8500.00m, importe = 1785.00m } } }));
        factura.GetProperty("tributos").GetRawText().ShouldBe("""{"total":0.00,"detalle":[]}""");
        (Texto(factura, "condicionVenta"), Texto(factura, "moneda"), Texto(factura, "observaciones")).ShouldBe(("Contado", "ARS", "Entrega a la tarde"));
        var receptor = factura.GetProperty("receptor");
        (receptor.GetProperty("docTipo").GetInt32(), Texto(receptor, "docNro"), Texto(receptor, "nombre"))
            .ShouldBe((80, "30712345671", RazonSocial("C01")));

        var renglon = factura.GetProperty("renglones").EnumerateArray().Single();
        (renglon.GetProperty("orden").GetInt32(), renglon.GetProperty("articuloId").GetInt32(), Texto(renglon, "articuloCodigo"), Texto(renglon, "unidad"),
            Importe(renglon, "descuento"), Importe(renglon, "neto"), Importe(renglon, "iva")).ShouldBe((1, PanId, "PAN01", "KG", 1_500m, 8_500m, 1_785m));
        var pago = factura.GetProperty("pagos").EnumerateArray().Single();
        (Texto(pago, "medioPago"), Importe(pago, "importe"), Texto(pago, "marcaTarjeta")).ShouldBe(("Efectivo", 10_285m, null));

        // Lo que quedó en la base: quién la emitió, el stock y el movimiento que la explica.
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM Documento WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
        (await StockAsync(PanId)).ShouldBe(99m);
        (await Api.EscalarAsync<int>($"""
            SELECT COUNT(*) FROM ArticuloKardex
            WHERE DocumentoId = {respuesta.Id} AND DocumentoLinea = 1 AND ArticuloId = {PanId} AND Impacto = 'R' AND Cantidad = 1
            """, Ct)).ShouldBe(1);

        // El Location lleva a la misma factura.
        (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data.GetRawText().ShouldBe(factura.GetRawText());
    }

    [Fact]
    public async Task Tarjeta_en_3_cuotas_suma_el_interes_solo_a_lo_financiado()
    {
        var factura = await EmitidaAsync(Venta([Vende(PanId)], [Efectivo(2_100m), Credito(10_000m, Plan3Id)], Tarjeta));

        (Importe(factura, "netoGravado"), Importe(factura.GetProperty("iva"), "total"), Importe(factura, "total"))
            .ShouldBe((11_239.67m, 2_360.33m, 13_600m));
        factura.GetProperty("renglones").EnumerateArray().Select(r => Texto(r, "tipo")).ShouldBe(["A", "I"]);
        factura.GetProperty("cuentaCorriente").ValueKind.ShouldBe(JsonValueKind.Null);
        var interes = factura.GetProperty("renglones").EnumerateArray().Last();
        (interes.GetProperty("orden").GetInt32(), interes.GetProperty("articuloId").ValueKind, Texto(interes, "descripcion"),
            Importe(interes, "neto"), Importe(interes, "iva")).ShouldBe((2, JsonValueKind.Null, "Interés Visa 3 cuotas", 1_239.67m, 260.33m));

        var tarjeta = factura.GetProperty("pagos").EnumerateArray().Single(p => Texto(p, "marcaTarjeta") is not null);
        (Importe(tarjeta, "importe"), Texto(tarjeta, "marcaTarjeta"), Texto(tarjeta, "plan"), tarjeta.GetProperty("cantidadCuotas").GetInt32(),
            Texto(tarjeta, "numeroReferencia")).ShouldBe((11_500m, "Visa", "Visa 3 cuotas", 3, "0001"));

        // El interés no es mercadería: no mueve stock.
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(1);
    }

    [Theory]
    [InlineData("RI", "FACTA", "Responsable Inscripto")]
    [InlineData("MO", "FACTA", "Monotributo")]
    [InlineData("MS", "FACTA", "Monotributista Social")]
    [InlineData("MP", "FACTA", "Monotributo Trabajador Independiente Promovido")]
    [InlineData("EX", "FACTB", "Exento")]
    [InlineData("CF", "FACTB", "Consumidor Final")]
    [InlineData("NC", "FACTB", "No Categorizado")]
    [InlineData("PE", "FACTB", "Proveedor del Exterior")]
    [InlineData("CE", "FACTB", "Cliente del Exterior")]
    [InlineData("IL", "FACTB", "IVA Liberado Ley 19.640")]
    [InlineData("NA", "FACTB", "IVA No Alcanzado")]
    public async Task La_letra_sale_de_la_categoria_del_cliente_y_la_factura_la_guarda(string categoria, string tipo, string descripcion)
    {
        await Api.EjecutarSqlAsync(
            $"UPDATE Cliente SET CategoriaIVAId = (SELECT Id FROM CategoriaIVA WHERE Codigo = '{categoria}') WHERE Id = {ClienteId}", Ct);

        var factura = await EmitidaAsync();

        Texto(factura, "tipoCodigo").ShouldBe(tipo);
        factura.GetProperty("receptor").GetProperty("docTipo").GetInt32().ShouldBe(80);
        Texto(factura.GetProperty("receptor"), "categoriaIVA").ShouldBe(descripcion);
    }

    [Fact]
    public async Task La_factura_conserva_la_categoria_de_IVA_aunque_despues_cambie_la_del_cliente()
    {
        var id = (await EmitidaAsync()).GetProperty("id").GetInt32();
        await Api.EjecutarSqlAsync(
            $"UPDATE Cliente SET CategoriaIVAId = (SELECT Id FROM CategoriaIVA WHERE Codigo = 'EX') WHERE Id = {ClienteId}", Ct);

        var vieja = (await Api.GetAsync($"{RutaComprobantes}/{id}", Ct)).Debe(HttpStatusCode.OK).Data;
        (Texto(vieja, "tipoCodigo"), Texto(vieja.GetProperty("receptor"), "categoriaIVA")).ShouldBe(("FACTA", "Responsable Inscripto"));
        Texto((await EmitidaAsync()).GetProperty("receptor"), "categoriaIVA").ShouldBe("Exento");
    }

    [Fact]
    public async Task Consumidor_final_va_sin_identificar_y_desde_10_millones_lleva_nombre_y_DNI()
    {
        var consumidorFinal = await CrearConsumidorFinalAsync();
        await Api.EjecutarSqlAsync($"UPDATE ListaPrecioDetalle SET Precio = 1000000 WHERE ArticuloId = {PanId}", Ct);
        object Compra(decimal cantidad, decimal total, object? receptor = null) =>
            Venta([Vende(PanId, cantidad)], [Efectivo(total)], cliente: consumidorFinal, receptor: receptor);

        var chica = await EmitidaAsync(Compra(1, 1_210_000m));
        (chica.GetProperty("receptor").GetProperty("docTipo").GetInt32(), Texto(chica.GetProperty("receptor"), "docNro")).ShouldBe((99, "0"));

        (await EmitirAsync(Compra(10, 12_100_000m))).Debe(ReglaDeNegocio, "FAC_RECEPTOR_REQUERIDO");
        await NadaEmitidoAsync(documentosPrevios: 1);

        var grande = (await EmitidaAsync(Compra(10, 12_100_000m, new { nombre = "Ana Pérez", dni = "30111222" }))).GetProperty("receptor");
        (grande.GetProperty("docTipo").GetInt32(), Texto(grande, "docNro"), Texto(grande, "nombre")).ShouldBe((96, "30111222", "Ana Pérez"));
    }

    [Fact]
    public async Task Exento_no_gravado_y_servicios_se_facturan_por_separado()
    {
        var sinIva = await Api.EscalarAsync<int>("SELECT Id FROM AlicuotaIVA WHERE Alicuota = 0", Ct);
        async Task<int> CrearAsync(string codigo, string tratamiento, decimal precio)
        {
            var id = (await AltaAsync(new
            {
                codigo, descripcion = codigo, articuloTipoId = "S", unidadMedidaId = UnidadId, controlaStock = false,
                alicuotaIVAId = sinIva, tratamientoIVA = tratamiento, codigos = Array.Empty<object>()
            })).Debe(HttpStatusCode.Created).Id;
            await CargarPrecioAsync(ListaId, id, precio);
            return id;
        }
        var exento = await CrearAsync("EXE", "E", 30m);
        var noGravado = await CrearAsync("NOG", "N", 7m);

        var factura = await EmitidaAsync(Venta([Vende(exento), Vende(PanId), Vende(noGravado, 2)], [Efectivo(12_144m)]));

        (Importe(factura, "netoGravado"), Importe(factura, "exento"), Importe(factura, "noGravado"), Importe(factura, "total"))
            .ShouldBe((10_000m, 30m, 14m, 12_144m));
        factura.GetProperty("iva").GetProperty("detalle").GetArrayLength().ShouldBe(1);
        // Solo el pan movió stock, y el movimiento dice que fue el segundo renglón.
        (await Api.EscalarAsync<short>("SELECT DocumentoLinea FROM ArticuloKardex", Ct)).ShouldBe((short)2);
    }

    [Fact]
    public async Task Un_articulo_repetido_descuenta_las_dos_cantidades()
    {
        await EmitidaAsync(Venta([Vende(PanId, 2), Vende(PanId, 1, precioUnitario: 5_000m)], [Efectivo(30_250m)]));

        (await StockAsync(PanId)).ShouldBe(97m);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ArticuloKardex", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task Los_pagos_tienen_que_dar_justo()
    {
        foreach (var importe in new[] { 12_099.99m, 12_100.01m })
            (await EmitirAsync(Venta([Vende(PanId)], [Efectivo(importe)]))).Debe(ReglaDeNegocio, "FAC_PAGOS_NO_COINCIDEN");

        await NadaEmitidoAsync();
    }

    [Fact]
    public async Task Sin_stock_no_se_emite_ni_se_consume_el_numero()
    {
        (await EmitirAsync(Venta([Vende(PanId, 101)], [Efectivo(1_222_100m)]))).Debe(ReglaDeNegocio, "ART_STOCK_INSUFICIENTE");
        await NadaEmitidoAsync();

        (await EmitidaAsync()).GetProperty("numero").GetInt64().ShouldBe(1);
    }

    [Fact]
    public async Task Sucursal_sin_punto_de_venta_no_factura()
    {
        var sinPunto = await CrearSucursalAsync();
        await CargarStockAsync(PanId, 5m, sinPunto);

        (await EmitirAsync(Venta([Vende(PanId)], [Efectivo(12_100m)], sucursal: sinPunto))).Codigos.ShouldBe(["DOC_SUCURSAL_SIN_PUNTO_VENTA"]);
        await NadaEmitidoAsync();
    }

    [Fact]
    public async Task El_cheque_todavia_no_se_acepta()
    {
        object cheque = new { tipoMedioPagoId = await MedioAsync("CHEQUE"), importe = 12_100m, numeroReferencia = "1" };
        (await EmitirAsync(Venta([Vende(PanId)], [cheque]))).Debe(ReglaDeNegocio, "FAC_CHEQUE_NO_DISPONIBLE");
        await NadaEmitidoAsync();
    }

    [Fact]
    public async Task Cliente_y_articulo_inactivos_o_sin_precio_no_se_venden()
    {
        var sinPrecio = await CrearArticuloAsync("SINP");
        (await EmitirAsync(Venta([Vende(sinPrecio, precioUnitario: 100m)], [Efectivo(121m)]))).Debe(ReglaDeNegocio, "LPR_ARTICULO_SIN_PRECIO");

        await Api.EjecutarSqlAsync($"UPDATE Cliente SET Activo = 0 WHERE Id = {ClienteId}; UPDATE Articulo SET Activo = 0 WHERE Id = {PanId}", Ct);
        (await EmitirAsync(Venta([Vende(PanId)], [Efectivo(12_100m)]))).Debe(ReglaDeNegocio, "FAC_CLIENTE_INACTIVO", "ART_ARTICULO_INACTIVO");
        await NadaEmitidoAsync();
    }

    [Theory]
    [InlineData("CondicionVenta", "Codigo = 'TARJETA'", 1)]
    // Son dos: una marca inactiva tampoco ofrece sus planes.
    [InlineData("MarcaTarjeta", "Id = 1", 2)]
    [InlineData("PlanFinanciacion", "Descripcion = 'Visa 3 cuotas'", 1)]
    public async Task Una_condicion_una_marca_o_un_plan_inactivos_no_se_usan(string tabla, string filtro, int errores)
    {
        await Api.EjecutarSqlAsync($"UPDATE {tabla} SET Activo = 0 WHERE {filtro}", Ct);
        try
        {
            (await EmitirAsync(Venta([Vende(PanId)], [Credito(12_100m, Plan3Id)], Tarjeta)))
                .Debe(HttpStatusCode.BadRequest, [.. Enumerable.Repeat("FAC_REFERENCIA_INEXISTENTE", errores)]);
            await NadaEmitidoAsync();
        }
        finally
        {
            // Son catálogos con semilla: nadie los vuelve a cargar entre tests.
            await Api.EjecutarSqlAsync($"UPDATE {tabla} SET Activo = 1 WHERE {filtro}", CancellationToken.None);
        }
    }

    [Fact]
    public async Task Referencias_que_no_existen_se_informan_todas_juntas()
    {
        object pago = new { tipoMedioPagoId = CreditoId, importe = 1m, marcaTarjetaId = Inexistente, planFinanciacionId = Inexistente, numeroReferencia = "1" };

        (await EmitirAsync(Venta([Vende(Inexistente)], [pago], Inexistente, Inexistente, sucursal: Inexistente)))
            .Debe(HttpStatusCode.BadRequest, [.. Enumerable.Repeat("FAC_REFERENCIA_INEXISTENTE", 6)]);
        await NadaEmitidoAsync();
    }

    [Fact]
    public async Task Cambiar_el_precio_pide_su_permiso()
    {
        object ConPrecio(decimal precio, decimal total) => Venta([Vende(PanId, precioUnitario: precio)], [Efectivo(total)]);
        var token = await TokenOperadorAsync();
        await Api.EjecutarSqlAsync($"""
            DELETE UsuarioPermiso WHERE UsuarioId = {Operador}
                AND PermisoId = (SELECT Id FROM Permiso WHERE Codigo = 'COMPROBANTES_CAMBIAR_PRECIO')
            """, Ct);

        (await EmitirAsync(ConPrecio(1m, 1.21m), token)).Debe(HttpStatusCode.Forbidden, "FAC_CAMBIO_PRECIO_SIN_PERMISO");
        (await EmitirAsync(Venta([Vende(PanId, descuentoPorcentaje: 50)], [Efectivo(6_050m)]), token))
            .Debe(HttpStatusCode.Forbidden, "FAC_CAMBIO_PRECIO_SIN_PERMISO");
        await NadaEmitidoAsync();

        (await EmitirAsync(ConPrecio(10_000m, 12_100m), token)).Debe(HttpStatusCode.Created);
    }

    public static TheoryData<string, string> PedidosMalFormados => new()
    {
        { """{"claveEmision":"00000000-0000-0000-0000-000000000000"}""", "ClaveEmision" },
        { """{"lineas":[]}""", "Lineas" },
        { """{"lineas":[null]}""", "Lineas[0]" },
        { """{"lineas":[{"articuloId":1,"cantidad":0}]}""", "Lineas[0].Cantidad" },
        { """{"lineas":[{"articuloId":1,"cantidad":1,"precioUnitario":0}]}""", "Lineas[0].PrecioUnitario" },
        { """{"lineas":[{"articuloId":1,"cantidad":1,"descuentoPorcentaje":100}]}""", "Lineas[0].DescuentoPorcentaje" },
        { """{"pagos":[]}""", "Pagos" },
        { """{"pagos":[null]}""", "Pagos[0]" },
        { """{"pagos":[{"tipoMedioPagoId":1,"importe":-1}]}""", "Pagos[0].Importe" },
        { """{"pagos":[{"tipoMedioPagoId":1,"importe":1.001}]}""", "Pagos[0].Importe" },
        { """{"pagos":null,"cuentaCorriente":{"cuentaCorrienteId":1,"importe":1,"cantidadCuotas":1}}""", "Pagos" },
        { """{"pagos":[],"cuentaCorriente":{"cuentaCorrienteId":0,"importe":1,"cantidadCuotas":1}}""", "CuentaCorriente.CuentaCorrienteId" },
        { """{"cuentaCorriente":{"cuentaCorrienteId":1,"importe":0,"cantidadCuotas":1}}""", "CuentaCorriente.Importe" },
        { """{"cuentaCorriente":{"cuentaCorrienteId":1,"importe":1.001,"cantidadCuotas":1}}""", "CuentaCorriente.Importe" },
        { """{"cuentaCorriente":{"cuentaCorrienteId":1,"importe":1,"cantidadCuotas":0}}""", "CuentaCorriente.CantidadCuotas" },
        { """{"cuentaCorriente":{"cuentaCorrienteId":1,"importe":1,"cantidadCuotas":61}}""", "CuentaCorriente.CantidadCuotas" },
        { """{"receptor":{"nombre":"","dni":"30111222"}}""", "Receptor.Nombre" },
        { """{"receptor":{"nombre":"Ana","dni":"30.111.222"}}""", "Receptor.Dni" },
        { """{"receptor":{"nombre":"Ana","dni":"30111222\n"}}""", "Receptor.Dni" }
    };

    [Theory]
    [MemberData(nameof(PedidosMalFormados))]
    public async Task Un_pedido_mal_formado_dice_que_campo_esta_mal(string cambio, string campo)
    {
        // Un pedido válido con un solo campo cambiado: el error no puede venir de otro lado.
        var pedido = JsonSerializer.SerializeToNode(Venta([Vende(PanId)], [Efectivo(12_100m)]))!.AsObject();
        foreach (var (clave, valor) in System.Text.Json.Nodes.JsonNode.Parse(cambio)!.AsObject())
            pedido[clave] = valor?.DeepClone();

        var respuesta = (await EmitirAsync(pedido)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        respuesta.Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe(campo);
        await NadaEmitidoAsync();
    }
}
