using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>DELETE: baja lógica de la cuenta y de sus autorizados, con RowVersion y sin deuda pendiente.</summary>
public class BajaCuentaCorrienteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    [Fact]
    public async Task Con_la_version_vieja_devuelve_409()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        (await ModificarAsync(cuenta.Id, new { userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 1m, activo = true }))
            .Debe(HttpStatusCode.OK);

        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        (await CuentasVivasAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task Sin_version_o_sin_usuario_devuelve_400()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await BorrarAsync(cuenta.Id, rowVersion: null)).Status.ShouldBe(HttpStatusCode.BadRequest);
        (await BorrarAsync(cuenta.Id, cuenta.RowVersion, userId: null)).Status.ShouldBe(HttpStatusCode.BadRequest);

        (await CuentasVivasAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task Cuenta_con_deuda_pendiente_devuelve_422()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        await AgregarDeudaAsync(cuenta.Id, clienteId, Catalogos.PesosId);

        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.UnprocessableEntity, "CCT_TIENE_DEUDA");

        (await CuentasVivasAsync(clienteId)).ShouldBe(1);
    }

    [Fact]
    public async Task Un_comprobante_anulado_no_cuenta_como_deuda_y_la_cuenta_se_puede_dar_de_baja()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        await AgregarDeudaAsync(cuenta.Id, clienteId, Catalogos.PesosId);
        await AnularDeudaAsync(cuenta.Id);

        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.OK);

        (await CuentasVivasAsync(clienteId)).ShouldBe(0);
    }

    [Fact]
    public async Task Baja_valida_borra_la_cuenta_y_sus_autorizados_y_deja_viva_la_otra_cuenta_con_deuda()
    {
        var titular = await CrearClienteAsync("A01", "2310101010");
        var autorizado = await CrearClienteAsync("B01", "2311111111");
        var enPesos = await CrearCuentaAsync(titular, Catalogos.PesosId);
        var enDolares = await CrearCuentaAsync(titular, Catalogos.DolaresId);
        await AgregarDeudaAsync(enDolares.Id, titular, Catalogos.DolaresId);
        await Api.EjecutarSqlAsync($"""
            INSERT ClienteCuentaCorrienteAutorizado(ClienteCuentaCorrienteId, ClienteId, Activo, CreateUserId)
            VALUES ({enPesos.Id}, {autorizado}, 1, {Usuario})
            """, Ct);

        (await BorrarAsync(enPesos.Id, enPesos.RowVersion)).Debe(HttpStatusCode.OK);

        var estado = await Api.EscalarAsync<string>($"""
            SELECT CONCAT(
                (SELECT CAST(IsDeleted AS int) FROM ClienteCuentaCorriente WHERE Id = {enPesos.Id}), '/',
                (SELECT DeletedUserId FROM ClienteCuentaCorriente WHERE Id = {enPesos.Id}), '/',
                (SELECT COUNT(*) FROM ClienteCuentaCorrienteAutorizado WHERE ClienteCuentaCorrienteId = {enPesos.Id} AND IsDeleted = 0), '/',
                (SELECT CAST(IsDeleted AS int) FROM ClienteCuentaCorriente WHERE Id = {enDolares.Id}))
            """, Ct);
        // Borrada por el usuario 3 (baja lógica), sin autorizados vivos; la de dólares sigue viva.
        estado.ShouldBe("1/3/0/0");
    }

    [Fact]
    public async Task La_cuenta_borrada_desaparece_de_las_consultas_y_el_cliente_vuelve_a_ser_elegible()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.OK);

        (await GetAsync(cuenta.Id)).Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");
        (await BorrarAsync(cuenta.Id, cuenta.RowVersion)).Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");
        (await Api.GetAsync($"MIGASOFT/clientes/{clienteId}", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetProperty("cuentasCorrientes").GetArrayLength().ShouldBe(0);
        (await ClientesSinCuentaAsync(Catalogos.PesosId, "A01")).ShouldContain(clienteId);
    }
}
