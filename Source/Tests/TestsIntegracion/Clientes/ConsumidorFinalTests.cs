using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>
/// Los clientes fijos para vender a quien no da sus datos: de su categoría, sin cuenta corriente, con el CUIT de la empresa
/// repetido entre ellos y asignados a una o a varias sucursales.
/// </summary>
public class ConsumidorFinalTests(ApiFixture api) : PruebaCliente(api)
{
    private Task<int> CategoriaCfAsync() => Api.EscalarAsync<int>("SELECT Id FROM CategoriaIVA WHERE Codigo = 'CF'", Ct);

    private async Task<RespuestaApi> AltaCfAsync(string codigo, string cuitBase, int? categoria = null, object? cuenta = null) =>
        await AltaAsync(new
        {
            codigo,
            cuit = Cuit.Valido(cuitBase),
            razonSocial = RazonSocial(codigo),
            categoriaIVAId = categoria ?? await CategoriaCfAsync(),
            esConsumidorFinal = true,
            fechaNacimiento = "1990-05-10",
            direcciones = new[] { Direccion(id: null, calle: "Mostrador") },
            contactos = Array.Empty<object>(),
            cuentaCorriente = cuenta
        });

    private Task<RespuestaApi> MarcarAsync(JsonElement detalle, bool? marca, int? categoria = null, bool activo = true) =>
        Api.PutAsync($"{Ruta}/{detalle.GetProperty("id").GetInt32()}", new
        {
            rowVersion = detalle.GetProperty("rowVersion").GetString(),
            codigo = detalle.GetProperty("codigo").GetString(),
            cuit = detalle.GetProperty("cuit").GetString(),
            razonSocial = "Otro nombre",
            categoriaIVAId = categoria ?? detalle.GetProperty("categoriaIVAId").GetInt32(),
            esConsumidorFinal = marca,
            fechaNacimiento = "1990-05-10",
            activo,
            direcciones = DireccionesActuales(detalle),
            contactos = Array.Empty<object>(),
            cuentasCorrientes = Array.Empty<object>()
        }, Ct);

    private object Cuenta() => new { monedaId = Catalogos.PesosId, limiteCredito = 1000 };

    private async Task<RespuestaApi> AsignarAsync(int? clienteId, int? sucursalId = null)
    {
        var id = sucursalId ?? Catalogos.SucursalId;
        var actual = (await Api.GetAsync($"MIGASOFT/sucursales/{id}", Ct)).Debe(HttpStatusCode.OK).Data;
        return await Api.PutAsync($"MIGASOFT/sucursales/{id}", new
        {
            rowVersion = actual.GetProperty("rowVersion").GetString(), codigo = actual.GetProperty("codigo").GetString(),
            descripcion = actual.GetProperty("descripcion").GetString(), prefijo = actual.GetProperty("prefijo").GetString(),
            clienteConsumidorFinalId = clienteId
        }, Ct);
    }

    private Task<int> AsignadoAsync(int? sucursalId = null) => Api.EscalarAsync<int>(
        $"SELECT ISNULL(ClienteConsumidorFinalId, 0) FROM Sucursal WHERE Id = {sucursalId ?? Catalogos.SucursalId}", Ct);

    [Fact]
    public async Task Puede_haber_varios_con_el_mismo_CUIT()
    {
        foreach (var codigo in new[] { "CF1", "CF2" })
        {
            var id = (await AltaCfAsync(codigo, "3099999999")).Debe(HttpStatusCode.Created).Id;
            (await DetalleAsync(id)).GetProperty("esConsumidorFinal").GetBoolean().ShouldBeTrue();
        }

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Cliente WHERE EsConsumidorFinal = 1", Ct)).ShouldBe(2);
        (await AltaCfAsync("CF2", "3099999999")).Debe(HttpStatusCode.Conflict, "CLI_CODIGO_DUPLICADO");
    }

    [Fact]
    public async Task El_CUIT_no_se_repite_entre_un_consumidor_final_y_un_cliente_comun()
    {
        await CrearClienteAsync("C01", "2012345678");
        (await AltaCfAsync("CF1", "2012345678")).Debe(HttpStatusCode.Conflict, "CLI_CUIT_DUPLICADO");

        (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created);
        (await AltaAsync(Alta("C02", "3099999999", [Direccion(id: null, calle: "Sur")], []))).Debe(HttpStatusCode.Conflict, "CLI_CUIT_DUPLICADO");
        (await ClientesGuardadosAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Con_el_CUIT_repetido_no_se_le_quita_la_marca()
    {
        var id = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;
        (await AltaCfAsync("CF2", "3099999999")).Debe(HttpStatusCode.Created);

        (await MarcarAsync(await DetalleAsync(id), marca: false)).Debe(HttpStatusCode.Conflict, "CLI_CUIT_DUPLICADO");
        (await DetalleAsync(id)).GetProperty("esConsumidorFinal").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Una_sucursal_lo_elige_lo_comparte_con_otra_y_lo_puede_dejar()
    {
        var id = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;

        (await AsignarAsync(id)).Debe(HttpStatusCode.OK).Data.GetProperty("clienteConsumidorFinalId").GetInt32().ShouldBe(id);
        var norte = (await Api.PostAsync("MIGASOFT/sucursales",
            new { codigo = "N", descripcion = "Norte", prefijo = "0002", clienteConsumidorFinalId = id }, Ct)).Debe(HttpStatusCode.Created);
        (await Api.GetAsync(norte.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data.GetProperty("clienteConsumidorFinalId").GetInt32().ShouldBe(id);
        (await AsignadoAsync(), await AsignadoAsync(norte.Id)).ShouldBe((id, id));

        // El PUT lleva el estado final: sin él, se queda sin ninguno.
        (await AsignarAsync(null)).Debe(HttpStatusCode.OK).Data.GetProperty("clienteConsumidorFinalId").ValueKind.ShouldBe(JsonValueKind.Null);
        (await AsignadoAsync(), await AsignadoAsync(norte.Id)).ShouldBe((0, id));
    }

    [Fact]
    public async Task Una_sucursal_no_elige_un_cliente_comun_inactivo_de_baja_ni_inexistente()
    {
        var comun = await CrearClienteAsync("C01", "2012345678");
        var inactivo = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;
        await Api.EjecutarSqlAsync($"UPDATE Cliente SET Activo = 0 WHERE Id = {inactivo}", Ct);
        var deBaja = (await AltaCfAsync("CF2", "3099999999")).Debe(HttpStatusCode.Created).Id;
        await BorrarClienteEnLaBaseAsync(deBaja);

        foreach (var clienteId in new[] { comun, inactivo, deBaja, Inexistente })
        {
            (await AsignarAsync(clienteId)).Debe(HttpStatusCode.BadRequest, "CAT_REFERENCIA_INEXISTENTE");
            (await Api.PostAsync("MIGASOFT/sucursales",
                    new { codigo = "N", descripcion = "Norte", prefijo = "0002", clienteConsumidorFinalId = clienteId }, Ct))
                .Debe(HttpStatusCode.BadRequest, "CAT_REFERENCIA_INEXISTENTE");
        }
        (await AsignadoAsync()).ShouldBe(0);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Sucursal", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Mientras_una_sucursal_lo_use_no_se_da_de_baja_ni_se_desactiva_ni_se_desmarca()
    {
        var id = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;
        (await AsignarAsync(id)).Debe(HttpStatusCode.OK);
        async Task<RespuestaApi[]> IntentarAsync() =>
        [
            await MarcarAsync(await DetalleAsync(id), marca: false),
            await MarcarAsync(await DetalleAsync(id), marca: null, activo: false),
            await BorrarAsync(id, (await DetalleAsync(id)).GetProperty("rowVersion").GetString())
        ];

        foreach (var respuesta in await IntentarAsync())
            respuesta.Debe(HttpStatusCode.UnprocessableEntity, "CLI_CONSUMIDOR_FINAL_DE_SUCURSAL");
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Cliente WHERE Id = {id} AND EsConsumidorFinal = 1 AND Activo = 1 AND IsDeleted = 0", Ct))
            .ShouldBe(1);

        // Sigue siendo editable en lo demás, y al soltarlo la sucursal se puede todo.
        (await MarcarAsync(await DetalleAsync(id), marca: null)).Debe(HttpStatusCode.OK);
        (await AsignarAsync(null)).Debe(HttpStatusCode.OK);
        foreach (var respuesta in await IntentarAsync())
            respuesta.Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Una_sucursal_dada_de_baja_no_lo_retiene()
    {
        var id = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;
        (await AsignarAsync(id)).Debe(HttpStatusCode.OK);
        await Api.EjecutarSqlAsync($"UPDATE Sucursal SET IsDeleted = 1 WHERE Id = {Catalogos.SucursalId}", Ct);

        (await BorrarAsync(id, (await DetalleAsync(id)).GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Tiene_que_ser_de_su_categoria_y_no_puede_nacer_con_cuenta()
    {
        (await AltaCfAsync("CF1", "3099999999", Catalogos.CategoriaIvaId, Cuenta()))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_CONSUMIDOR_FINAL_CATEGORIA", "CLI_CONSUMIDOR_FINAL_CON_CUENTA");
        (await ClientesGuardadosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Editarlo_sin_mandar_la_marca_no_se_la_quita_y_se_puede_quitar_a_proposito()
    {
        var id = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;

        (await MarcarAsync(await DetalleAsync(id), marca: null)).Debe(HttpStatusCode.OK);
        var editado = await DetalleAsync(id);
        (editado.GetProperty("razonSocial").GetString(), editado.GetProperty("esConsumidorFinal").GetBoolean()).ShouldBe(("Otro nombre", true));

        (await MarcarAsync(editado, marca: false)).Debe(HttpStatusCode.OK);
        (await DetalleAsync(id)).GetProperty("esConsumidorFinal").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task No_se_marca_a_un_titular_ni_a_un_autorizado()
    {
        var titular = await CrearClienteAsync("C01", "2012345678");
        var autorizado = await CrearClienteAsync("C02", "2022345678");
        var cuenta = (await Api.PostAsync("MIGASOFT/cuentas-corrientes",
            new { clienteId = titular, monedaId = Catalogos.PesosId, limiteCredito = 1000 }, Ct)).Debe(HttpStatusCode.Created).Id;
        (await Api.PostAsync($"MIGASOFT/cuentas-corrientes/{cuenta}/autorizados", new { clienteId = autorizado }, Ct)).Debe(HttpStatusCode.Created);

        foreach (var id in new[] { titular, autorizado })
        {
            (await MarcarAsync(await DetalleAsync(id), marca: true, await CategoriaCfAsync()))
                .Debe(HttpStatusCode.UnprocessableEntity, "CLI_CONSUMIDOR_FINAL_CON_CUENTA");
            (await DetalleAsync(id)).GetProperty("esConsumidorFinal").GetBoolean().ShouldBeFalse();
        }
    }

    [Fact]
    public async Task No_se_le_abre_una_cuenta_ni_se_lo_autoriza_ni_aparece_para_elegirlo()
    {
        var consumidorFinal = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created).Id;
        var titular = await CrearClienteAsync("C01", "2012345678");
        var cuenta = (await Api.PostAsync("MIGASOFT/cuentas-corrientes",
            new { clienteId = titular, monedaId = Catalogos.PesosId, limiteCredito = 1000 }, Ct)).Debe(HttpStatusCode.Created).Id;

        (await Api.PostAsync("MIGASOFT/cuentas-corrientes",
            new { clienteId = consumidorFinal, monedaId = Catalogos.PesosId, limiteCredito = 1000 }, Ct))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_CONSUMIDOR_FINAL");
        (await Api.PostAsync($"MIGASOFT/cuentas-corrientes/{cuenta}/autorizados", new { clienteId = consumidorFinal }, Ct))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_CONSUMIDOR_FINAL");
        var paraElegir = await Api.GetAsync($"MIGASOFT/cuentas-corrientes/clientes-sin-cuenta?monedaId={Catalogos.PesosId}&q=Cliente&limite=10", Ct);
        paraElegir.Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE ClienteId = {consumidorFinal}", Ct)).ShouldBe(0);
    }
}
