using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>El cliente fijo para vender a quien no da sus datos: uno solo, de su categoría y sin cuenta corriente.</summary>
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

    private Task<RespuestaApi> MarcarAsync(JsonElement detalle, bool? marca, int? categoria = null) =>
        Api.PutAsync($"{Ruta}/{detalle.GetProperty("id").GetInt32()}", new
        {
            rowVersion = detalle.GetProperty("rowVersion").GetString(),
            codigo = detalle.GetProperty("codigo").GetString(),
            cuit = detalle.GetProperty("cuit").GetString(),
            razonSocial = "Otro nombre",
            categoriaIVAId = categoria ?? detalle.GetProperty("categoriaIVAId").GetInt32(),
            esConsumidorFinal = marca,
            fechaNacimiento = "1990-05-10",
            activo = true,
            direcciones = DireccionesActuales(detalle),
            contactos = Array.Empty<object>(),
            cuentasCorrientes = Array.Empty<object>()
        }, Ct);

    private object Cuenta() => new { monedaId = Catalogos.PesosId, limiteCredito = 1000 };

    [Fact]
    public async Task Hay_uno_solo_y_dado_de_baja_deja_el_lugar()
    {
        var primero = (await AltaCfAsync("CF1", "3099999999")).Debe(HttpStatusCode.Created);
        (await DetalleAsync(primero.Id)).GetProperty("esConsumidorFinal").GetBoolean().ShouldBeTrue();

        (await AltaCfAsync("CF2", "3088888888")).Debe(HttpStatusCode.Conflict, "CLI_CONSUMIDOR_FINAL_EN_USO");
        (await ClientesGuardadosAsync()).ShouldBe(1);

        await BorrarClienteEnLaBaseAsync(primero.Id);
        (await AltaCfAsync("CF2", "3088888888")).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Dos_marcados_a_la_vez_dejan_uno_solo()
    {
        var otro = await CrearClienteAsync("C01", "2012345678");
        object cuerpo = new
        {
            codigo = "CF1", cuit = Cuit.Valido("3099999999"), razonSocial = "CF", categoriaIVAId = await CategoriaCfAsync(),
            esConsumidorFinal = true, fechaNacimiento = "1990-05-10",
            direcciones = new[] { Direccion(id: null, calle: "Mostrador") }, contactos = Array.Empty<object>()
        };

        await ChocarConUnAltaEnCursoAsync(
            $"UPDATE Cliente SET EsConsumidorFinal = 1 WHERE Id = {otro}", Ruta, cuerpo, "CLI_CONSUMIDOR_FINAL_EN_USO");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Cliente WHERE EsConsumidorFinal = 1", Ct)).ShouldBe(1);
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
