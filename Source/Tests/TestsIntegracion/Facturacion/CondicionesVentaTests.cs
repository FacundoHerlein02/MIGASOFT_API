using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>Condiciones de venta (fijas, solo cambia el descuento) y medios de pago (solo lectura).</summary>
public class CondicionesVentaTests(ApiFixture api) : PruebaFinanciacion(api)
{
    private Task<int> IdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM CondicionVenta WHERE Codigo = '{codigo}'", Ct);

    private Task<string> GuardadoAsync() => Api.EscalarAsync<string>(
        "SELECT STRING_AGG(CONCAT(Codigo, '|', Descripcion, '|', DescuentoPorcentaje, '|', CAST(RequiereCuentaCorriente AS int)), ' ') WITHIN GROUP (ORDER BY Codigo) FROM CondicionVenta", Ct);

    private async Task<RespuestaApi> ModificarAsync(int id, object? descuentoPorcentaje) =>
        await Api.PutAsync($"{RutaCondiciones}/{id}", new { rowVersion = await VersionAsync("CondicionVenta", id), descuentoPorcentaje }, Ct);

    [Fact]
    public async Task La_lista_trae_las_tres_fijas_y_solo_cuenta_corriente_genera_deuda()
    {
        var data = (await Api.GetAsync(RutaCondiciones, Ct)).Debe(HttpStatusCode.OK).Data;

        data.EnumerateArray().Select(c => (c.GetProperty("codigo").GetString(), c.GetProperty("descuentoPorcentaje").GetDecimal(),
                c.GetProperty("requiereCuentaCorriente").GetBoolean(), c.GetProperty("activo").GetBoolean()))
            .ShouldBe([("CONTADO", 0m, false, true), ("CUENTA_CORRIENTE", 0m, true, true), ("TARJETA", 0m, false, true)]);
    }

    [Fact]
    public async Task Cambiar_el_descuento_guarda_solo_eso_con_su_autor()
    {
        var id = await IdAsync("CONTADO");

        var respuesta = (await ModificarAsync(id, 15.25m)).Debe(HttpStatusCode.OK);

        respuesta.Data.GetProperty("descuentoPorcentaje").GetDecimal().ShouldBe(15.25m);
        respuesta.RowVersion.ShouldBe(await VersionAsync("CondicionVenta", id));
        var leida = (await Api.GetAsync($"{RutaCondiciones}/{id}", Ct)).Debe(HttpStatusCode.OK);
        leida.Data.GetRawText().ShouldBe(respuesta.Data.GetRawText());
        (await GuardadoAsync()).ShouldBe("CONTADO|Contado|15.25|0 CUENTA_CORRIENTE|Cuenta Corriente|0.00|1 TARJETA|Tarjeta de Credito|0.00|0");
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM CondicionVenta WHERE Id = {id} AND UpdatedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-0.01)]
    [InlineData(100.0)]
    [InlineData(15.255)]
    public async Task Un_descuento_invalido_devuelve_400_y_no_cambia_nada(double? descuento)
    {
        var antes = await GuardadoAsync();

        CampoConError(await ModificarAsync(await IdAsync("CONTADO"), descuento)).ShouldBe("DescuentoPorcentaje");

        (await GuardadoAsync()).ShouldBe(antes);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(99.99)]
    public async Task Los_extremos_validos_se_guardan(double descuento)
    {
        var id = await IdAsync("TARJETA");

        (await ModificarAsync(id, descuento)).Debe(HttpStatusCode.OK);

        (await Api.EscalarAsync<decimal>($"SELECT DescuentoPorcentaje FROM CondicionVenta WHERE Id = {id}", Ct)).ShouldBe((decimal)descuento);
    }

    [Fact]
    public async Task Con_una_version_vieja_o_sin_ella_no_cambia()
    {
        var id = await IdAsync("CONTADO");
        var vieja = await VersionAsync("CondicionVenta", id);
        (await ModificarAsync(id, 10)).Debe(HttpStatusCode.OK);

        (await Api.PutAsync($"{RutaCondiciones}/{id}", new { rowVersion = vieja, descuentoPorcentaje = 20 }, Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        CampoConError(await Api.PutAsync($"{RutaCondiciones}/{id}", new { descuentoPorcentaje = 20 }, Ct)).ShouldBe("RowVersion");

        (await Api.EscalarAsync<decimal>($"SELECT DescuentoPorcentaje FROM CondicionVenta WHERE Id = {id}", Ct)).ShouldBe(10m);
    }

    [Fact]
    public async Task Una_inexistente_devuelve_404()
    {
        (await Api.GetAsync($"{RutaCondiciones}/{Inexistente}", Ct)).Debe(HttpStatusCode.NotFound, "FAC_CONDICION_VENTA_NO_ENCONTRADA");
        (await ModificarAsync(Inexistente, 10)).Debe(HttpStatusCode.NotFound, "FAC_CONDICION_VENTA_NO_ENCONTRADA");
    }

    [Fact]
    public Task Los_medios_de_pago_vienen_por_descripcion_sin_los_inactivos_ni_los_dados_de_baja() => ConFilasTemporalesAsync(
        $"""
        INSERT TipoMedioPago(Codigo, Descripcion, Activo, IsDeleted, CreateUserId)
        VALUES ('INACTIVO_TEST', 'Inactivo', 0, 0, {Usuario}), ('BAJA_TEST', 'Baja', 1, 1, {Usuario});
        """,
        "DELETE TipoMedioPago WHERE Codigo IN ('INACTIVO_TEST', 'BAJA_TEST');",
        async () =>
        {
            var data = (await Api.GetAsync("MIGASOFT/medios-pago", Ct)).Debe(HttpStatusCode.OK).Data;

            data.EnumerateArray().Select(m => (m.GetProperty("codigo").GetString(), m.GetProperty("esTarjeta").GetBoolean(),
                    m.GetProperty("requiereReferencia").GetBoolean()))
                .ShouldBe([("CHEQUE", false, true), ("EFECTIVO", false, false), ("TARJETA_CREDITO", true, true),
                    ("TARJETA_DEBITO", true, true), ("TRANSFERENCIA", false, true)]);
        });
}
