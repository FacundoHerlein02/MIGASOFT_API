using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>POST MIGASOFT/cuentas-corrientes: una cuenta por cliente y por moneda, para un cliente existente.</summary>
public class AltaCuentaCorrienteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    [Fact]
    public async Task Alta_valida_devuelve_la_cuenta_con_titular_moneda_y_version_y_la_guarda()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");

        var respuesta = (await AltaAsync(new
        {
            userId = Usuario, clienteId, monedaId = Catalogos.PesosId, limiteCredito = 1000m, observaciones = "alta ABM"
        })).Debe(HttpStatusCode.Created);

        respuesta.Data.GetProperty("clienteId").GetInt32().ShouldBe(clienteId);
        respuesta.Data.GetProperty("clienteRazonSocial").GetString().ShouldBe(RazonSocial("A01"));
        respuesta.Data.GetProperty("monedaCodigo").GetString().ShouldBe("ARS");
        respuesta.Data.GetProperty("limiteCredito").GetDecimal().ShouldBe(1000m);
        respuesta.Data.GetProperty("activo").GetBoolean().ShouldBeTrue();
        respuesta.RowVersion.ShouldNotBeNullOrEmpty();

        var guardada = await Api.EscalarAsync<string>($"""
            SELECT CONCAT(ClienteId, '/', MonedaId, '/', LimiteCredito, '/', Observaciones, '/', CAST(Activo AS int), '/', CreateUserId)
            FROM ClienteCuentaCorriente WHERE Id = {respuesta.Id}
            """, Ct);
        guardada.ShouldBe($"{clienteId}/{Catalogos.PesosId}/1000.00/alta ABM/1/{Usuario}");
    }

    [Fact]
    public async Task Segunda_cuenta_del_cliente_en_la_misma_moneda_devuelve_409()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await AltaAsync(new { userId = Usuario, clienteId, monedaId = Catalogos.PesosId }))
            .Debe(HttpStatusCode.Conflict, "CCT_CUENTA_DUPLICADA");

        (await CuentasVivasAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task El_cliente_puede_tener_una_cuenta_en_cada_moneda()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        await CrearCuentaAsync(clienteId, Catalogos.DolaresId);

        (await CuentasVivasAsync(clienteId)).ShouldBe(2);
    }

    [Fact]
    public async Task Cliente_y_moneda_inexistentes_devuelven_los_dos_errores_juntos()
    {
        (await AltaAsync(new { userId = Usuario, clienteId = Inexistente, monedaId = Inexistente }))
            .Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE", "CCT_REFERENCIA_INEXISTENTE");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteCuentaCorriente", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_cliente_borrado_no_puede_ser_titular()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        await BorrarClienteEnLaBaseAsync(clienteId);

        (await AltaAsync(new { userId = Usuario, clienteId, monedaId = Catalogos.PesosId }))
            .Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE");

        (await CuentasVivasAsync(clienteId)).ShouldBe(0);
    }

    [Fact]
    public async Task Sin_usuario_y_con_limite_negativo_lo_rechaza_FluentValidation_con_un_error_por_campo()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");

        (await AltaAsync(new { userId = 0, clienteId, monedaId = Catalogos.PesosId, limiteCredito = -5m }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA");

        (await CuentasVivasAsync(clienteId)).ShouldBe(0);
    }

    [Fact]
    public async Task Despues_de_la_baja_se_puede_crear_otra_cuenta_en_la_misma_moneda()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.OK);

        // El índice único está filtrado por IsDeleted = 0: la cuenta borrada no cuenta.
        await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await CuentasVivasAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task Una_cuenta_creada_por_otro_usuario_mientras_tanto_la_detecta_la_validacion_previa()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        await Api.EjecutarSqlAsync($"""
            INSERT ClienteCuentaCorriente(ClienteId, MonedaId, Activo, CreateUserId)
            VALUES ({clienteId}, {Catalogos.PesosId}, 1, {Usuario})
            """, Ct);

        (await AltaAsync(new { userId = Usuario, clienteId, monedaId = Catalogos.PesosId }))
            .Debe(HttpStatusCode.Conflict, "CCT_CUENTA_DUPLICADA");
    }
}
