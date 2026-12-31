using BizFacturacion.Domain;

namespace TestsUnidad.Facturacion;

/// <summary>Importes de una factura: descuentos, IVA por alícuota, reparto de centavos e interés de la tarjeta.</summary>
public class CalculadoraFacturaTests
{
    private const int General = 5;
    private const int Reducida = 4;
    private const int Cero = 3;

    private static RenglonVenta Gravado(decimal precio, decimal cantidad = 1, decimal descuento = 0) =>
        new(cantidad, precio, descuento, "G", General, 21m);

    private static RenglonVenta Reducido(decimal precio) => new(1, precio, 0, "G", Reducida, 10.5m);

    private static RenglonVenta SinIva(string tratamiento, decimal precio) => new(1, precio, 0, tratamiento, Cero, 0m);

    private static IReadOnlyList<RenglonCalculado> Calcular(decimal descuento, params RenglonVenta[] renglones) =>
        CalculadoraFactura.CalcularArticulos(renglones, descuento).Value!;

    [Fact]
    public void Contado_con_15_por_ciento_de_descuento_cobra_el_IVA_sobre_el_precio_ya_descontado()
    {
        var totales = CalculadoraFactura.Totalizar(Calcular(15m, Gravado(10_000m)));

        totales.ShouldBe(new TotalesFactura(SubTotal: 10_000m, Descuento: 1_500m, NetoGravado: 8_500m, NoGravado: 0, Exento: 0, IVA: 1_785m));
        totales.Total.ShouldBe(10_285m);
    }

    [Fact]
    public void El_IVA_se_calcula_sobre_el_total_y_los_centavos_se_reparten_entre_los_renglones()
    {
        // 10 renglones de $10,02: renglón por renglón daría 2,10 x 10 = 21,00; sobre el total son 21,04.
        var renglones = Calcular(0, [.. Enumerable.Repeat(Gravado(10.02m), 10)]);

        renglones.Sum(r => r.IVA).ShouldBe(21.04m);
        renglones.Select(r => r.IVA).ShouldBe([2.11m, 2.11m, 2.11m, 2.11m, 2.10m, 2.10m, 2.10m, 2.10m, 2.10m, 2.10m]);
    }

    [Fact]
    public void El_descuento_del_renglon_y_el_de_la_condicion_se_aplican_uno_despues_del_otro()
    {
        var renglon = Calcular(10m, Gravado(100m, cantidad: 2, descuento: 50m)).Single();

        renglon.ShouldBe(new RenglonCalculado(2, 100m, Descuento: 110m, "G", General, 21m, Neto: 90m, IVA: 18.90m));
    }

    [Fact]
    public void Lo_gravado_lo_exento_y_lo_no_gravado_van_por_separado()
    {
        var totales = CalculadoraFactura.Totalizar(
            Calcular(0, Gravado(100m), Reducido(200m), SinIva("E", 30m), SinIva("N", 7m)));

        totales.ShouldBe(new TotalesFactura(SubTotal: 337m, Descuento: 0, NetoGravado: 300m, NoGravado: 7m, Exento: 30m, IVA: 42m));
        totales.Total.ShouldBe(379m);
    }

    [Fact]
    public void El_interes_es_un_renglon_con_su_IVA_adentro()
    {
        // Venta de 12.100: 2.100 en efectivo y 10.000 en 3 cuotas con 15 % de interés.
        var articulos = Calcular(0, Gravado(10_000m));

        var interes = CalculadoraFactura.CalcularIntereses(articulos, [1_500m]).Single().Single();

        interes.ShouldBe(new RenglonCalculado(1, 1_239.67m, 0, "G", General, 21m, 1_239.67m, 260.33m));
        CalculadoraFactura.Totalizar([.. articulos, interes]).Total.ShouldBe(13_600m);
    }

    [Fact]
    public void Con_varias_alicuotas_el_interes_se_reparte_segun_lo_que_pesa_cada_una()
    {
        // Con IVA: 121 al 21 %, 110,50 al 10,5 % y 68,50 exento. Son 300: el interés de 30 es un 10 % de cada parte.
        var articulos = Calcular(0, Gravado(100m), Reducido(100m), SinIva("E", 68.50m));

        var renglones = CalculadoraFactura.CalcularIntereses(articulos, [30m]).Single();

        renglones.Select(r => (r.TratamientoIVA, r.AlicuotaIVAId, r.Neto, r.IVA)).ShouldBe(
            [("G", General, 10m, 2.10m), ("G", Reducida, 10m, 1.05m), ("E", Cero, 6.85m, 0m)]);
    }

    [Fact]
    public void Una_parte_sin_centavos_para_repartir_no_genera_un_renglon_en_cero()
    {
        var articulos = Calcular(0, Gravado(100_000m), SinIva("E", 0.01m));

        CalculadoraFactura.CalcularIntereses(articulos, [1m]).Single().ShouldHaveSingleItem().TratamientoIVA.ShouldBe("G");
    }

    [Fact]
    public void Un_importe_desmedido_se_rechaza_en_vez_de_desbordar()
    {
        var renglon = Gravado(precio: 99_999_999_999_999.9999m, cantidad: 999_999.9999m);

        CalculadoraFactura.CalcularArticulos([.. Enumerable.Repeat(renglon, 200)], 0).Errors
            .Select(e => e.Code).ShouldBe(["FAC_IMPORTE_EXCESIVO"]);
        CalculadoraFactura.CalcularArticulos([Gravado(CalculadoraFactura.ImporteMaximo)], 0).IsSuccess.ShouldBeTrue();
    }

    /// <summary>Lo que controla ARCA, sobre 500 ventas distintas con una semilla fija: ninguna puede perder ni sumar un centavo.</summary>
    [Fact]
    public void Los_renglones_siempre_suman_el_total_y_el_IVA_coincide_con_su_base()
    {
        var azar = new Random(2026);
        for (var venta = 0; venta < 500; venta++)
        {
            RenglonVenta[] renglones = [.. Enumerable.Range(0, azar.Next(1, 30)).Select(_ =>
            {
                var precio = azar.Next(1, 5_000_000) / 10_000m;
                return azar.Next(4) switch
                {
                    0 => Reducido(precio),
                    1 => SinIva("E", precio),
                    2 => SinIva("N", precio),
                    _ => Gravado(precio, azar.Next(1, 90_000) / 10_000m, azar.Next(0, 5000) / 100m)
                };
            })];
            var articulos = Calcular(azar.Next(0, 3000) / 100m, renglones);
            var totalVenta = CalculadoraFactura.Totalizar(articulos).Total;
            if (totalVenta == 0)
                continue;

            decimal[] intereses = [.. Enumerable.Range(0, azar.Next(0, 4)).Select(_ => azar.Next(1, 100_000) / 100m)];
            var conceptos = CalculadoraFactura.CalcularIntereses(articulos, intereses);
            RenglonCalculado[] todos = [.. articulos, .. conceptos.SelectMany(c => c)];

            conceptos.Select(c => c.Sum(r => r.Total)).ShouldBe(intereses, $"venta {venta}");
            CalculadoraFactura.Totalizar(todos).Total.ShouldBe(totalVenta + intereses.Sum(), $"venta {venta}");
            todos.ShouldAllBe(r => r.Neto >= 0 && r.IVA >= 0 && r.Descuento >= 0);
            foreach (var alicuota in todos.GroupBy(r => (r.TratamientoIVA, r.AlicuotaIVA)))
            {
                var esperado = Math.Round(alicuota.Sum(r => r.Neto) * alicuota.Key.AlicuotaIVA / 100, 2, MidpointRounding.AwayFromZero);
                Math.Abs(alicuota.Sum(r => r.IVA) - esperado).ShouldBeLessThanOrEqualTo(0.01m, $"venta {venta}");
            }
        }
    }
}
