using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>La venta de mostrador: sin cliente va al consumidor final de la sucursal, propio o compartido con otras.</summary>
public class VentaConsumidorFinalTests(ApiFixture api) : PruebaFactura(api)
{
    private object Mostrador(int? sucursal = null, int? cliente = null, Guid? clave = null) =>
        Venta([Vende(PanId)], [Efectivo(12_100m)], sucursal: sucursal, cliente: cliente, clave: clave, sinCliente: cliente is null);

    /// <summary>Otra sucursal con stock que factura con el mismo punto de venta.</summary>
    private async Task<int> OtraSucursalAsync()
    {
        var id = await CrearSucursalAsync();
        await Api.EjecutarSqlAsync(
            $"UPDATE Sucursal SET PuntoVentaId = (SELECT PuntoVentaId FROM Sucursal WHERE Id = {Catalogos.SucursalId}) WHERE Id = {id}", Ct);
        await CargarStockAsync(PanId, 5m, id);
        return id;
    }

    private static int Cliente(JsonElement factura) => factura.GetProperty("clienteId").GetInt32();

    [Fact]
    public async Task Sin_cliente_sale_una_B_sin_identificar_a_nombre_del_consumidor_final_de_la_sucursal()
    {
        var consumidorFinal = await CrearConsumidorFinalAsync();

        var factura = await EmitidaAsync(Mostrador());

        var receptor = factura.GetProperty("receptor");
        (Cliente(factura), Texto(factura, "tipoCodigo"), receptor.GetProperty("docTipo").GetInt32(), Texto(receptor, "docNro"),
            Texto(receptor, "categoriaIVA")).ShouldBe((consumidorFinal, "FACTB", 99, "0", "Consumidor Final"));
        (await Api.EscalarAsync<int>("SELECT ClienteId FROM Comprobante", Ct)).ShouldBe(consumidorFinal);
    }

    [Fact]
    public async Task Dos_sucursales_pueden_compartirlo()
    {
        var compartido = await CrearConsumidorFinalAsync();
        var otra = await OtraSucursalAsync();
        await AsignarConsumidorFinalAsync(compartido, otra);

        Cliente(await EmitidaAsync(Mostrador())).ShouldBe(compartido);
        Cliente(await EmitidaAsync(Mostrador(otra))).ShouldBe(compartido);
    }

    [Fact]
    public async Task Cada_sucursal_puede_tener_el_suyo_y_no_vende_con_el_de_otra()
    {
        var centro = await CrearConsumidorFinalAsync("CF1");
        var otra = await OtraSucursalAsync();
        var norte = await CrearConsumidorFinalAsync("CF2", otra);

        Cliente(await EmitidaAsync(Mostrador())).ShouldBe(centro);
        Cliente(await EmitidaAsync(Mostrador(otra))).ShouldBe(norte);
        Cliente(await EmitidaAsync(Mostrador(cliente: centro))).ShouldBe(centro);

        (await EmitirAsync(Mostrador(cliente: norte))).Debe(ReglaDeNegocio, "FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Documento", Ct)).ShouldBe(3);
    }

    [Fact]
    public async Task Una_sucursal_sin_consumidor_final_le_vende_solo_a_un_cliente()
    {
        (await EmitirAsync(Mostrador())).Debe(ReglaDeNegocio, "FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL");
        await NadaEmitidoAsync();

        Cliente(await EmitidaAsync(Mostrador(cliente: ClienteId))).ShouldBe(ClienteId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Un_cliente_en_cero_no_es_lo_mismo_que_sin_cliente(int cliente)
    {
        await CrearConsumidorFinalAsync();

        (await EmitirAsync(Mostrador(cliente: cliente))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        await NadaEmitidoAsync();
    }

    [Fact]
    public async Task Repetir_el_pedido_sin_cliente_devuelve_la_misma_aunque_la_sucursal_haya_cambiado_de_consumidor_final()
    {
        await CrearConsumidorFinalAsync("CF1");
        var venta = Mostrador(clave: Guid.NewGuid());
        var primera = await EmitidaAsync(venta);
        await CrearConsumidorFinalAsync("CF2");

        (await EmitidaAsync(venta)).GetRawText().ShouldBe(primera.GetRawText());
        await NadaEmitidoAsync(documentosPrevios: 1);
    }
}
