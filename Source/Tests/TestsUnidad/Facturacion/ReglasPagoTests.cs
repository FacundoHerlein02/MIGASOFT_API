using BizFacturacion.Commands;
using BizFacturacion.Domain;
using BizFacturacion.Entities;

namespace TestsUnidad.Facturacion;

/// <summary>Con qué se puede pagar en cada condición de venta y qué datos lleva cada medio.</summary>
public class ReglasPagoTests
{
    private const int Visa = 1;
    private const int Cabal = 4;

    private static readonly TipoMedioPago Efectivo = Medio("EFECTIVO");
    private static readonly TipoMedioPago Transferencia = Medio("TRANSFERENCIA", referencia: true);
    private static readonly TipoMedioPago Cheque = Medio("CHEQUE", referencia: true);
    private static readonly TipoMedioPago Credito = Medio("TARJETA_CREDITO", tarjeta: true, referencia: true);
    private static readonly TipoMedioPago Debito = Medio("TARJETA_DEBITO", tarjeta: true, referencia: true);

    private static TipoMedioPago Medio(string codigo, bool tarjeta = false, bool referencia = false) =>
        new() { Id = 1, Codigo = codigo, Descripcion = codigo, EsTarjeta = tarjeta, RequiereReferencia = referencia };

    private static PlanFinanciacion Plan(short cuotas = 3, decimal coeficiente = 1.15m, int? marca = Visa) =>
        new() { Id = 8, Descripcion = "Plan", MarcaTarjetaId = marca, CantidadCuotas = cuotas, Coeficiente = coeficiente };

    private static PagoResuelto Pago(TipoMedioPago medio, int? marca = null, PlanFinanciacion? plan = null, string? referencia = "1", decimal importe = 100m) =>
        new(new PagoVenta(medio.Id, importe, marca, plan?.Id, referencia), medio, plan);

    private static string[] Codigos(string condicion, params PagoResuelto[] pagos) =>
        [.. ReglasPago.Validar(condicion, pagos).Errors.Select(e => e.Code)];

    [Fact]
    public void Contado_admite_todo_medio_en_un_pago() =>
        Codigos("CONTADO", Pago(Efectivo, referencia: null), Pago(Transferencia), Pago(Debito, Visa), Pago(Credito, Visa),
            Pago(Credito, Visa, Plan(cuotas: 1, coeficiente: 1m))).ShouldBeEmpty();

    [Theory]
    [InlineData(3, 1.15)]
    [InlineData(3, 1.0)]
    [InlineData(1, 1.05)]
    public void Contado_no_admite_cuotas_ni_interes(short cuotas, double coeficiente) =>
        Codigos("CONTADO", Pago(Credito, Visa, Plan(cuotas, (decimal)coeficiente))).ShouldBe(["FAC_CONTADO_FINANCIADO"]);

    [Fact]
    public void Tarjeta_se_combina_con_otros_medios_pero_lleva_al_menos_un_plan()
    {
        Codigos("TARJETA", Pago(Efectivo, referencia: null), Pago(Credito, Visa, Plan())).ShouldBeEmpty();
        Codigos("TARJETA", Pago(Efectivo, referencia: null), Pago(Credito, Visa)).ShouldBe(["FAC_TARJETA_SIN_PLAN"]);
    }

    [Fact]
    public void El_plan_tiene_que_ser_de_la_marca_con_la_que_se_paga()
    {
        Codigos("TARJETA", Pago(Credito, Cabal, Plan())).ShouldBe(["FAC_PLAN_DE_OTRA_MARCA"]);
        // Un plan propio es de la empresa, para cuenta corriente: no lo da ninguna tarjeta.
        Codigos("TARJETA", Pago(Credito, Visa, Plan(marca: null))).ShouldBe(["FAC_PLAN_DE_OTRA_MARCA"]);
    }

    [Fact]
    public void El_debito_no_lleva_plan() =>
        Codigos("TARJETA", Pago(Debito, Visa, Plan())).ShouldBe(["FAC_DEBITO_CON_PLAN"]);

    [Fact]
    public void Cada_medio_pide_sus_datos_y_rechaza_los_que_no_son_suyos()
    {
        Codigos("CONTADO", Pago(Transferencia, referencia: null)).ShouldBe(["FAC_PAGO_SIN_REFERENCIA"]);
        Codigos("CONTADO", Pago(Credito, referencia: null)).ShouldBe(["FAC_PAGO_SIN_REFERENCIA", "FAC_PAGO_SIN_MARCA"]);
        Codigos("CONTADO", Pago(Efectivo, Visa)).ShouldBe(["FAC_PAGO_NO_ES_TARJETA"]);
        Codigos("TARJETA", Pago(Efectivo, plan: Plan())).ShouldBe(["FAC_PAGO_NO_ES_TARJETA"]);
    }

    [Fact]
    public void El_cheque_todavia_no_se_acepta() =>
        Codigos("CONTADO", Pago(Cheque)).ShouldBe(["FAC_CHEQUE_NO_DISPONIBLE"]);

    [Fact]
    public void El_interes_se_redondea_al_centavo_y_sin_plan_es_cero()
    {
        Pago(Credito, Visa, Plan(), importe: 10_000m).Interes.ShouldBe(1_500m);
        Pago(Credito, Visa, Plan(coeficiente: 1.15m), importe: 0.70m).Interes.ShouldBe(0.11m);
        Pago(Credito, Visa).Interes.ShouldBe(0m);
    }

    [Fact]
    public void Los_pagos_cubren_la_venta_justa_y_el_error_dice_los_dos_importes()
    {
        PagoVenta[] pagos = [new(1, 100m, null, null, null), new(1, 21m, null, null, null)];

        ReglasPago.ValidarImporte(pagos, financiado: 0m, 121m).IsSuccess.ShouldBeTrue();
        ReglasPago.ValidarImporte(pagos, financiado: 79m, 200m).IsSuccess.ShouldBeTrue();
        ReglasPago.ValidarImporte(pagos, financiado: 0m, 121.01m).Errors.Single().Code.ShouldBe("FAC_PAGOS_NO_COINCIDEN");
        ReglasPago.ValidarImporte(pagos, financiado: 0m, 12_100.50m).Errors.Single().Message.ShouldContain("$121,00 y la venta es de $12.100,50");
    }
}
