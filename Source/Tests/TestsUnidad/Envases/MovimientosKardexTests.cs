using BizEnvases.Domain;
using BizEnvases.Entities;

namespace TestsUnidad.Envases;

/// <summary>
/// Invariantes de envases (AGENTS.md §2): 'S' suma stock y baja la deuda del cliente; 'R' resta stock y sube la deuda.
/// Sin cliente (null o 0) es un ajuste: no toca el saldo del cliente.
/// </summary>
public class MovimientosKardexTests
{
    private const string Ingreso = "ING";
    private const string Entrega = "ENT";

    private static readonly Dictionary<string, string> Impactos = new()
    {
        [Ingreso] = ImpactoMovimiento.Suma,
        [Entrega] = ImpactoMovimiento.Resta
    };

    private static EnvaseKardex Movimiento(string tipo, int cantidad, int? clienteId = null, int envaseId = 1, int sucursalId = 1) => new()
    {
        TipoMovimientoId = tipo,
        Cantidad = cantidad,
        ClienteId = clienteId,
        EnvaseId = envaseId,
        SucursalId = sucursalId
    };

    [Theory]
    [InlineData("S", true)]
    [InlineData("R", true)]
    [InlineData("X", false)]
    [InlineData(null, false)]
    public void Solo_S_y_R_son_impactos_validos(string? impacto, bool esperado) =>
        ImpactoMovimiento.EsValido(impacto).ShouldBe(esperado);

    [Fact]
    public void Stock_suma_los_S_y_resta_los_R_agrupando_por_envase_y_sucursal()
    {
        var deltas = MovimientosKardex.CalcularDeltasStock(
        [
            Movimiento(Ingreso, 10),
            Movimiento(Entrega, 3, clienteId: 5),
            Movimiento(Ingreso, 7, sucursalId: 2)
        ], Impactos);

        deltas.ShouldBe([new DeltaStock(1, 1, 7), new DeltaStock(1, 2, 7)], ignoreOrder: true);
    }

    [Fact]
    public void Saldo_del_cliente_sube_con_R_y_baja_con_S()
    {
        var deltas = MovimientosKardex.CalcularDeltasSaldo(
        [
            Movimiento(Entrega, 5, clienteId: 9),
            Movimiento(Ingreso, 2, clienteId: 9)
        ], Impactos);

        deltas.ShouldBe([new DeltaSaldo(9, 1, 3)]);
    }

    [Fact]
    public void Un_ajuste_sin_cliente_no_toca_ningun_saldo()
    {
        var deltas = MovimientosKardex.CalcularDeltasSaldo(
        [
            Movimiento(Ingreso, 10, clienteId: null),
            Movimiento(Entrega, 4, clienteId: 0)
        ], Impactos);

        deltas.ShouldBeEmpty();
    }
}
