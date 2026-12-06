using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>DELETE: baja lógica del cliente con todo su agregado, si no adeuda envases ni cuenta corriente.</summary>
public class BajaClienteTests(ApiFixture api) : PruebaCliente(api)
{
    [Fact]
    public async Task Baja_valida_borra_logicamente_todo_el_agregado()
    {
        var id = (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [Mail("a@mail.com")],
            new { monedaId = Catalogos.PesosId }))).Debe(HttpStatusCode.Created).Id;
        var detalle = await DetalleAsync(id);

        (await BorrarAsync(id, detalle.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);

        var vivas = await Api.EscalarAsync<int>($"""
            SELECT (SELECT COUNT(*) FROM Cliente WHERE Id = {id} AND IsDeleted = 0)
                 + (SELECT COUNT(*) FROM ClienteDireccion WHERE ClienteId = {id} AND IsDeleted = 0)
                 + (SELECT COUNT(*) FROM ClienteContacto WHERE ClienteId = {id} AND IsDeleted = 0)
                 + (SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE ClienteId = {id} AND IsDeleted = 0)
            """, Ct);
        vivas.ShouldBe(0);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Cliente WHERE Id = {id}", Ct)).ShouldBe(1, "es baja lógica: la fila queda");
    }

    [Fact]
    public async Task El_cliente_borrado_desaparece_del_GET_y_del_browse()
    {
        var borrado = await CrearClienteAsync("C01", "2310101010");
        var vivo = await CrearClienteAsync("C02", "2311111111");
        (await BorrarAsync(borrado, (await DetalleAsync(borrado)).GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);

        (await Api.GetAsync($"{Ruta}/{borrado}", Ct)).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
        (await BorrarAsync(borrado, "AAAAAAAAAAE=")).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
        var encontrados = (await Api.GetAsync($"{Ruta}/buscar?q=C0&limite=50", Ct)).Debe(HttpStatusCode.OK);
        encontrados.Data.EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ShouldBe([vivo]);
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409()
    {
        var id = await CrearClienteAsync("C01", "2310101010");
        var original = await DetalleAsync(id);
        (await ModificarAsync(original, DireccionesActuales(original), [], razonSocial: "Cambio")).Debe(HttpStatusCode.OK);

        (await BorrarAsync(id, original.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }

    [Fact]
    public async Task Sin_version_devuelve_400()
    {
        var id = await CrearClienteAsync("C01", "2310101010");

        (await BorrarAsync(id, rowVersion: null)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");
    }

    [Fact]
    public async Task Si_adeuda_envases_devuelve_422()
    {
        var id = await CrearClienteAsync("C01", "2310101010");
        await Api.EjecutarSqlAsync($"""
            INSERT Envase(Codigo, Descripcion, CreateUserId) VALUES ('B20', 'Bidón 20 L', {Usuario});
            INSERT ClienteEnvaseSaldo(ClienteId, EnvaseId, CantidadPrestada, CreateUserId) VALUES ({id}, SCOPE_IDENTITY(), 2, {Usuario});
            """, Ct);

        (await BorrarAsync(id, (await DetalleAsync(id)).GetProperty("rowVersion").GetString()))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_ADEUDA_ENVASES");
    }

    [Fact]
    public async Task Si_tiene_deuda_en_cuenta_corriente_devuelve_422()
    {
        var id = (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [], new { monedaId = Catalogos.PesosId })))
            .Debe(HttpStatusCode.Created).Id;
        var detalle = await DetalleAsync(id);
        await AgregarDeudaAsync(detalle.GetProperty("cuentasCorrientes")[0].GetProperty("id").GetInt32(), id, Catalogos.PesosId);

        (await BorrarAsync(id, detalle.GetProperty("rowVersion").GetString()))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_DEUDA_CUENTA_CORRIENTE");
    }

    [Fact]
    public async Task Un_comprobante_anulado_no_cuenta_como_deuda_y_el_cliente_se_puede_dar_de_baja()
    {
        var id = (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [], new { monedaId = Catalogos.PesosId })))
            .Debe(HttpStatusCode.Created).Id;
        var detalle = await DetalleAsync(id);
        var cuentaId = detalle.GetProperty("cuentasCorrientes")[0].GetProperty("id").GetInt32();
        await AgregarDeudaAsync(cuentaId, id, Catalogos.PesosId);
        await AnularDeudaAsync(cuentaId);

        (await BorrarAsync(id, detalle.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);
    }

    // El titular responde por lo que compran sus autorizados: mientras su cuenta tenga deuda, de quien sea, no se va.
    [Fact]
    public async Task Si_un_autorizado_adeuda_en_la_cuenta_del_titular_el_titular_no_se_puede_dar_de_baja()
    {
        var (titular, cuentaId, autorizado) = await TitularConAutorizadoAsync();
        await AgregarDeudaAsync(cuentaId, autorizado, Catalogos.PesosId);

        (await BorrarAsync(titular, (await DetalleAsync(titular)).GetProperty("rowVersion").GetString()))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_DEUDA_CUENTA_CORRIENTE");
    }

    [Fact]
    public async Task Cuando_el_titular_paga_lo_del_autorizado_el_titular_se_puede_dar_de_baja()
    {
        var (titular, cuentaId, autorizado) = await TitularConAutorizadoAsync();
        await AgregarDeudaAsync(cuentaId, autorizado, Catalogos.PesosId);
        await PagarDeudaAsync(cuentaId, titular);

        (await BorrarAsync(titular, (await DetalleAsync(titular)).GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_autorizado_que_adeuda_en_una_cuenta_ajena_no_se_puede_dar_de_baja()
    {
        var (_, cuentaId, autorizado) = await TitularConAutorizadoAsync();
        await AgregarDeudaAsync(cuentaId, autorizado, Catalogos.PesosId);

        (await BorrarAsync(autorizado, (await DetalleAsync(autorizado)).GetProperty("rowVersion").GetString()))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_DEUDA_CUENTA_CORRIENTE");
    }

    private async Task<(int Titular, int CuentaId, int Autorizado)> TitularConAutorizadoAsync()
    {
        var titular = await CrearClienteAsync("T01", "2310101010");
        var autorizado = await CrearClienteAsync("A01", "2311111111");
        var cuentaId = (await Api.PostAsync("MIGASOFT/cuentas-corrientes",
            new { userId = Usuario, clienteId = titular, monedaId = Catalogos.PesosId }, Ct)).Debe(HttpStatusCode.Created).Id;
        (await Api.PostAsync($"MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados",
            new { userId = Usuario, clienteId = autorizado }, Ct)).Debe(HttpStatusCode.Created);
        return (titular, cuentaId, autorizado);
    }
}
