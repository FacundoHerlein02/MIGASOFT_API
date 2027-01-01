using BizFacturacion.Commands;
using BizFacturacion.Domain;
using BizFacturacion.QueryResults;

namespace TestsUnidad.Facturacion;

/// <summary>Letra, receptor, pedido repetido y desglose de impuestos.</summary>
public class ReglasFacturaTests
{
    private const decimal Tope = 10_000_000m;
    private static readonly ParametrosFacturacion Parametros = new(Tope);
    private static readonly DatosReceptor Ana = new(" Ana Pérez ", "30111222");

    private static ClienteVenta Cliente(bool consumidorFinal) =>
        new(3, "Panadería Sur", "30712345678", 1, consumidorFinal ? "B" : "A", consumidorFinal, Activo: true);

    [Theory]
    [InlineData("A", "FACTA")]
    [InlineData("B", "FACTB")]
    [InlineData("C", null)]
    public void Cada_letra_tiene_su_tipo_de_factura(string letra, string? tipo) =>
        ReglasFactura.TipoFactura(letra).ShouldBe(tipo);

    [Fact]
    public void Un_cliente_se_declara_con_su_CUIT_aunque_la_venta_sea_grande() =>
        ReglasFactura.ResolverReceptor(Cliente(consumidorFinal: false), null, Tope * 2, Parametros).Value
            .ShouldBe(new Receptor(80, "30712345678", "Panadería Sur"));

    [Fact]
    public void Un_cliente_con_CUIT_no_admite_otro_receptor() =>
        ReglasFactura.ResolverReceptor(Cliente(consumidorFinal: false), Ana, 100m, Parametros).Errors
            .Select(e => e.Code).ShouldBe(["FAC_RECEPTOR_NO_CORRESPONDE"]);

    [Fact]
    public void Consumidor_final_va_sin_identificar_hasta_un_centavo_antes_del_tope()
    {
        ReglasFactura.ResolverReceptor(Cliente(consumidorFinal: true), null, Tope - 0.01m, Parametros).Value
            .ShouldBe(new Receptor(99, "0", "Panadería Sur"));

        ReglasFactura.ResolverReceptor(Cliente(consumidorFinal: true), null, Tope, Parametros).Errors
            .Select(e => e.Code).ShouldBe(["FAC_RECEPTOR_REQUERIDO"]);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(20_000_000)]
    public void Consumidor_final_con_sus_datos_va_con_nombre_y_DNI(int total) =>
        ReglasFactura.ResolverReceptor(Cliente(consumidorFinal: true), Ana, total, Parametros).Value
            .ShouldBe(new Receptor(96, "30111222", "Ana Pérez"));

    private static readonly AltaFacturaCommand Pedido = new(7, Guid.NewGuid(), 1, 3, null, 1, null, null,
        [new LineaVenta(10, 2m, null, 0), new LineaVenta(11, 1m, null, 0)],
        [new PagoVenta(1, 50m, null, null, null), new PagoVenta(4, 50m, 1, 8, "123")], CuentaCorriente: null, PuedeCambiarPrecio: false);

    private static readonly FacturaEmitida Emitida = new(900, 7, 1, 3, 1, new Receptor(80, "30712345678", "Sur"),
        [new LineaEmitida(10, 2.0000m, 30.0000m), new LineaEmitida(11, 1m, 22.6446m)],
        [new PagoEmitido(4, 1, 8, "123", 57.50m, 1.15m), new PagoEmitido(1, null, null, null, 50m, null)], Deuda: null);

    private static readonly VentaCuentaCorriente Financiado = new(55, 100_000m, 3);
    private static readonly DeudaEmitida Deuda = new(55, 3, 110_000m, 1.10m);

    [Fact]
    public void A_cuenta_corriente_es_la_misma_venta_si_coinciden_la_cuenta_las_cuotas_y_lo_financiado()
    {
        bool EsLaMisma(DeudaEmitida? deuda, VentaCuentaCorriente? pedido) =>
            ReglasFactura.EsLaMisma(Emitida with { Deuda = deuda }, Pedido with { CuentaCorriente = pedido });

        EsLaMisma(Deuda, Financiado).ShouldBeTrue();
        EsLaMisma(Deuda, Financiado with { CuentaCorrienteId = 56 }).ShouldBeFalse();
        EsLaMisma(Deuda, Financiado with { CantidadCuotas = 6 }).ShouldBeFalse();
        EsLaMisma(Deuda, Financiado with { Importe = 110_000m }).ShouldBeFalse();
        EsLaMisma(Deuda, null).ShouldBeFalse();
        EsLaMisma(null, Financiado).ShouldBeFalse();
    }

    [Fact]
    public void El_mismo_pedido_es_la_misma_venta_aunque_los_pagos_vengan_en_otro_orden() =>
        ReglasFactura.EsLaMisma(Emitida, Pedido).ShouldBeTrue();

    [Fact]
    public void El_mismo_pedido_con_precio_y_receptor_cargados_es_la_misma_venta() =>
        ReglasFactura.EsLaMisma(
                Emitida with { Receptor = new Receptor(96, "30111222", "Ana") },
                Pedido with
                {
                    Receptor = new DatosReceptor(" Ana ", "30111222"),
                    Lineas = [Pedido.Lineas[0] with { PrecioUnitario = 30m }, Pedido.Lineas[1]]
                })
            .ShouldBeTrue();

    [Theory]
    [InlineData("Ana", "30111223")]
    [InlineData("Eva", "30111222")]
    [InlineData(null, null)]
    public void Con_otro_comprador_o_sin_el_es_otra_venta(string? nombre, string? dni) =>
        ReglasFactura.EsLaMisma(
                Emitida with { Receptor = new Receptor(96, "30111222", "Ana") },
                Pedido with { Receptor = nombre is null ? null : new DatosReceptor(nombre, dni!) })
            .ShouldBeFalse();

    /// <summary>El consumidor final de la sucursal pudo cambiar entre los dos pedidos: alcanza con que haya ido a uno.</summary>
    [Theory]
    [InlineData(99, true)]
    [InlineData(80, false)]
    public void Sin_cliente_es_la_misma_venta_solo_si_fue_a_consumidor_final(short docTipo, bool esLaMisma) =>
        ReglasFactura.EsLaMisma(Emitida with { Receptor = new Receptor(docTipo, "0", "CF") }, Pedido with { ClienteId = null })
            .ShouldBe(esLaMisma);

    public static TheoryData<string, AltaFacturaCommand> PedidosDistintos => new()
    {
        { "otro usuario", Pedido with { UserId = 8 } },
        { "otra sucursal", Pedido with { SucursalId = 2 } },
        { "otro cliente", Pedido with { ClienteId = 4 } },
        { "otra condición", Pedido with { CondicionVentaId = 3 } },
        { "otra cantidad", Pedido with { Lineas = [Pedido.Lineas[0] with { Cantidad = 3m }, Pedido.Lineas[1]] } },
        { "un artículo menos", Pedido with { Lineas = [Pedido.Lineas[0]] } },
        { "un artículo más", Pedido with { Lineas = [.. Pedido.Lineas, new LineaVenta(12, 1m, null, 0)] } },
        { "otro precio", Pedido with { Lineas = [Pedido.Lineas[0] with { PrecioUnitario = 31m }, Pedido.Lineas[1]] } },
        { "con el DNI", Pedido with { Receptor = new DatosReceptor("Ana", "30111222") } },
        { "otro efectivo", Pedido with { Pagos = [Pedido.Pagos[0] with { Importe = 51m }, Pedido.Pagos[1]] } },
        { "otro importe en cuotas", Pedido with { Pagos = [Pedido.Pagos[0], Pedido.Pagos[1] with { Importe = 57.50m }] } },
        { "otro plan", Pedido with { Pagos = [Pedido.Pagos[0], Pedido.Pagos[1] with { PlanFinanciacionId = 9 }] } },
        { "otro cupón", Pedido with { Pagos = [Pedido.Pagos[0], Pedido.Pagos[1] with { NumeroReferencia = "124" }] } },
        { "un pago menos", Pedido with { Pagos = [Pedido.Pagos[0]] } }
    };

    [Theory]
    [MemberData(nameof(PedidosDistintos), DisableDiscoveryEnumeration = true)]
    public void Cualquier_diferencia_es_otra_venta(string caso, AltaFacturaCommand pedido) =>
        ReglasFactura.EsLaMisma(Emitida, pedido).ShouldBeFalse(caso);

    [Fact]
    public void El_IVA_se_agrupa_por_alicuota_y_deja_afuera_lo_exento_y_lo_no_gravado()
    {
        static RenglonComprobante Renglon(string tratamiento, decimal alicuota, decimal neto, decimal iva) =>
            new(1, "A", null, null, null, "x", 1, neto, 0, tratamiento, alicuota, neto, iva);

        DesgloseImpuestos.Iva([Renglon("G", 21m, 100m, 21m), Renglon("G", 0m, 5m, 0m), Renglon("E", 0m, 9m, 0m),
                Renglon("G", 21m, 10m, 2.10m), Renglon("N", 0m, 8m, 0m)])
            .ShouldBe([new IvaPorAlicuota(0m, 5m, 0m), new IvaPorAlicuota(21m, 110m, 23.10m)]);
    }

    [Fact]
    public void Los_tributos_se_agrupan_por_tipo_con_el_detalle_de_cada_provincia()
    {
        TributoComprobante ba = new("Percepción IIBB", "Buenos Aires", 100m, 3m, 3m), cba = new("Percepción IIBB", "Córdoba", 100m, 2m, 2m),
            nacional = new("Impuestos internos", null, 100m, 1m, 1m);

        var tributos = DesgloseImpuestos.Tributos([ba, nacional, cba]);

        tributos.Select(t => (t.Tipo, t.Total)).ShouldBe([("Percepción IIBB", 5m), ("Impuestos internos", 1m)]);
        tributos[0].Jurisdicciones.ShouldBe([ba, cba]);
        tributos[1].Jurisdicciones.ShouldBe([nacional]);
    }
}
