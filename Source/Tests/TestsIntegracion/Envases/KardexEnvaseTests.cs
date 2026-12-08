using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>
/// POST MIGASOFT/envases/movimientos: el lote se registra entero o no se registra nada. Nunca queda stock negativo
/// ni un cliente con envases a favor (AGENTS.md §2).
/// </summary>
public class KardexEnvaseTests(ApiFixture api) : PruebaEnvase(api)
{
    [Fact]
    public async Task Un_ingreso_sin_cliente_crea_el_stock_y_no_toca_saldos()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 10))).Debe(HttpStatusCode.OK);

        (await StockAsync()).ShouldBe(10);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteEnvaseSaldo", Ct)).ShouldBe(0);
        (await MovimientosGuardadosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Entrega_a_un_cliente_baja_el_stock_y_le_sube_la_deuda()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10))).Debe(HttpStatusCode.OK);

        (await RegistrarAsync(Movimiento(Entrega, 4, clienteId))).Debe(HttpStatusCode.OK);

        (await StockAsync()).ShouldBe(6);
        (await SaldoAsync(clienteId)).ShouldBe(4);
        // La fila de saldo nueva lleva su autor: antes quedaba en 0, un usuario que no existe.
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM ClienteEnvaseSaldo WHERE ClienteId = {clienteId}", Ct))
            .ShouldBe(Operador);
    }

    [Fact]
    public async Task Devolucion_de_un_cliente_sube_el_stock_y_le_baja_la_deuda()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10), Movimiento(Entrega, 4, clienteId))).Debe(HttpStatusCode.OK);

        (await RegistrarAsync(Movimiento(Devolucion, 3, clienteId))).Debe(HttpStatusCode.OK);

        (await StockAsync()).ShouldBe(9);
        (await SaldoAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task Entregar_mas_que_el_stock_devuelve_422_y_no_registra_nada()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 5))).Debe(HttpStatusCode.OK);

        (await RegistrarAsync(Movimiento(Entrega, 6, clienteId))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_STOCK_NEGATIVO");

        (await StockAsync()).ShouldBe(5);
        (await SaldoAsync(clienteId)).ShouldBe(-1);
        (await MovimientosGuardadosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Entregar_un_envase_que_nunca_tuvo_stock_devuelve_422() =>
        (await RegistrarAsync(Movimiento(Entrega, 1))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_STOCK_INSUFICIENTE");

    [Fact]
    public async Task Devolver_mas_de_lo_que_adeuda_devuelve_422_y_deshace_tambien_el_stock()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10), Movimiento(Entrega, 2, clienteId))).Debe(HttpStatusCode.OK);

        (await RegistrarAsync(Movimiento(Devolucion, 3, clienteId))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_SALDO_A_FAVOR");

        // El stock se actualiza antes que el saldo: el rollback tiene que deshacer los dos.
        (await StockAsync()).ShouldBe(8);
        (await SaldoAsync(clienteId)).ShouldBe(2);
    }

    [Fact]
    public async Task Un_cliente_que_nunca_retiro_no_puede_devolver()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10))).Debe(HttpStatusCode.OK);

        (await RegistrarAsync(Movimiento(Devolucion, 1, clienteId))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_CLIENTE_NO_ADEUDA");

        (await StockAsync()).ShouldBe(10);
    }

    [Fact]
    public async Task El_lote_se_evalua_neto_y_si_falla_no_queda_ningun_movimiento()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");

        // Ingresa 5 y entrega 8 en el mismo lote: el neto deja el stock en -3.
        (await RegistrarAsync(Movimiento(Ingreso, 5), Movimiento(Entrega, 8, clienteId)))
            .Debe(HttpStatusCode.UnprocessableEntity, "ENV_STOCK_INSUFICIENTE");

        (await MovimientosGuardadosAsync()).ShouldBe(0);
        (await StockAsync()).ShouldBe(-1);
    }

    [Fact]
    public async Task Un_tipo_de_movimiento_inexistente_devuelve_422() =>
        (await RegistrarAsync(Movimiento("X", 1))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_TIPO_MOV_IMPACTO_INVALIDO");

    [Fact]
    public async Task Cantidad_cero_fecha_futura_o_lote_vacio_los_rechaza_FluentValidation()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 0))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await RegistrarAsync(Movimiento(Ingreso, 1, fecha: DateTime.Today.AddDays(2)))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await RegistrarAsync()).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await MovimientosGuardadosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Consultas_de_movimientos_por_id_y_por_cliente()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10), Movimiento(Entrega, 4, clienteId))).Debe(HttpStatusCode.OK);
        var entregaId = await Api.EscalarAsync<int>($"SELECT Id FROM EnvaseKardex WHERE ClienteId = {clienteId}", Ct);

        (await Api.GetAsync($"MIGASOFT/envases/movimientos/{entregaId}", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetProperty("cantidad").GetInt32().ShouldBe(4);
        (await Api.GetAsync($"MIGASOFT/envases/movimientos/{Inexistente}", Ct))
            .Debe(HttpStatusCode.NotFound, "ENV_MOVIMIENTO_NO_ENCONTRADO");
        (await Api.GetAsync($"MIGASOFT/clientes/{clienteId}/movimientos-envases", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Listado_con_detalle_filtra_por_cliente_y_con_0_trae_todos()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10), Movimiento(Entrega, 4, clienteId))).Debe(HttpStatusCode.OK);

        var delCliente = (await Api.GetAsync($"MIGASOFT/envases/movimientos?clienteId={clienteId}", Ct)).Debe(HttpStatusCode.OK);
        delCliente.Data.EnumerateArray().Single().GetProperty("razonSocial").GetString().ShouldBe(RazonSocial("C01"));

        (await Api.GetAsync("MIGASOFT/envases/movimientos", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task Stock_por_envase_muestra_sucursal_y_cantidad()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 7))).Debe(HttpStatusCode.OK);

        var stock = (await Api.GetAsync($"MIGASOFT/envases/stock?envaseId={EnvaseId}", Ct)).Debe(HttpStatusCode.OK).Data.EnumerateArray().Single();

        stock.GetProperty("stock").GetInt32().ShouldBe(7);
        stock.GetProperty("sucursal").GetString().ShouldBe("Sucursal de prueba");
    }
}
