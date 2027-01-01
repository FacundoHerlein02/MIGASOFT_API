using BizCuentasCorrientes.Domain;

namespace TestsUnidad.CuentasCorrientes;

/// <summary>Cómo se reparte la deuda en cuotas y cuándo vence cada una.</summary>
public class CalendarioCuotasTests
{
    private static readonly DateOnly Enero31 = new(2027, 1, 31);

    private static IReadOnlyList<Cuota> Cuotas(decimal importe, short cantidad, DateOnly? fecha = null, short primera = 1, short entre = 1) =>
        CalendarioCuotas.Armar(importe, cantidad, fecha ?? Enero31, primera, entre).Value!;

    [Fact]
    public void Los_centavos_que_sobran_van_en_la_ultima_cuota()
    {
        Cuotas(110_000m, 3).Select(c => c.Importe).ShouldBe([36_666.66m, 36_666.66m, 36_666.68m]);
        Cuotas(100m, 1).Select(c => c.Importe).ShouldBe([100m]);
        Cuotas(0.05m, 3).Select(c => c.Importe).ShouldBe([0.01m, 0.01m, 0.03m]);
    }

    [Theory]
    [InlineData(1234.57, 7)]
    [InlineData(999999999999.99, 60)]
    public void Las_cuotas_suman_siempre_la_deuda_justa(double importe, short cantidad) =>
        Cuotas((decimal)importe, cantidad).Sum(c => c.Importe).ShouldBe((decimal)importe);

    [Fact]
    public void Cada_una_vence_el_mismo_dia_que_la_venta_o_el_ultimo_si_el_mes_es_mas_corto() =>
        Cuotas(400m, 4).Select(c => (c.Numero, c.FechaVencimiento)).ShouldBe([
            ((short)1, new DateOnly(2027, 2, 28)), ((short)2, new DateOnly(2027, 3, 31)),
            ((short)3, new DateOnly(2027, 4, 30)), ((short)4, new DateOnly(2027, 5, 31))]);

    [Fact]
    public void Respeta_los_meses_del_plan() =>
        Cuotas(300m, 3, new DateOnly(2026, 11, 15), primera: 2, entre: 3).Select(c => c.FechaVencimiento)
            .ShouldBe([new DateOnly(2027, 1, 15), new DateOnly(2027, 4, 15), new DateOnly(2027, 7, 15)]);

    [Fact]
    public void Si_no_alcanza_para_un_centavo_por_cuota_se_rechaza()
    {
        CalendarioCuotas.Armar(0.03m, 3, Enero31, 1, 1).IsSuccess.ShouldBeTrue();
        CalendarioCuotas.Armar(0.02m, 3, Enero31, 1, 1).Errors.Select(e => e.Code).ShouldBe(["CCT_CUOTAS_EXCESIVAS"]);
    }
}
