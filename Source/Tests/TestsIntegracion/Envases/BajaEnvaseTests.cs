using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>DELETE: baja lógica del envase, si no tiene stock vigente ni clientes que lo adeuden.</summary>
public class BajaEnvaseTests(ApiFixture api) : PruebaEnvase(api)
{
    private const string Ruta = "MIGASOFT/envases";

    // Un usuario existente distinto del operador: la URL lo informa como autor y la API lo tiene que ignorar.
    private const int OtroUsuario = 3;

    private async Task<string> VersionAsync(int id) =>
        (await Api.GetAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.OK).RowVersion;

    private Task<RespuestaApi> BorrarAsync(int id, string? rowVersion) =>
        Api.DeleteAsync(rowVersion is null
            ? $"{Ruta}/{id}"
            : $"{Ruta}/{id}?rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);

    [Fact]
    public async Task Baja_valida_borra_logicamente_con_el_usuario_y_el_envase_deja_de_existir()
    {
        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId))).Debe(HttpStatusCode.OK);

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Envase WHERE Id = {EnvaseId} AND IsDeleted = 1 AND DeletedUserId = {Operador} AND DeletedDateUtc IS NOT NULL", Ct))
            .ShouldBe(1, "es baja lógica: la fila queda marcada con quién y cuándo");
        (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.NotFound, "ENV_NO_ENCONTRADO");
        (await Api.GetAsync(Ruta, Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await BorrarAsync(EnvaseId, "AAAAAAAAAAE=")).Debe(HttpStatusCode.NotFound, "ENV_NO_ENCONTRADO");
    }

    [Fact]
    public async Task El_codigo_de_un_envase_dado_de_baja_se_puede_volver_a_usar()
    {
        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId))).Debe(HttpStatusCode.OK);

        var nuevo = await CrearEnvaseAsync("B20", "Bidón 20 L nuevo");

        nuevo.ShouldNotBe(EnvaseId);
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409_y_no_borra()
    {
        var vieja = await VersionAsync(EnvaseId);
        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { codigo = "B20", descripcion = "Cambio", rowVersion = vieja }, Ct))
            .Debe(HttpStatusCode.OK);

        (await BorrarAsync(EnvaseId, vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Envase WHERE Id = {EnvaseId} AND IsDeleted = 0", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Sin_version_devuelve_400_y_no_borra()
    {
        (await BorrarAsync(EnvaseId, rowVersion: null)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Envase WHERE Id = {EnvaseId} AND IsDeleted = 0", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task La_baja_guarda_el_usuario_del_token_aunque_la_URL_informe_otro()
    {
        var version = Uri.EscapeDataString(await VersionAsync(EnvaseId));

        (await Api.DeleteAsync($"{Ruta}/{EnvaseId}?userId={OtroUsuario}&rowVersion={version}", Ct)).Debe(HttpStatusCode.OK);

        (await Api.EscalarAsync<int>($"SELECT DeletedUserId FROM Envase WHERE Id = {EnvaseId} AND IsDeleted = 1", Ct))
            .ShouldBe(Operador);
    }

    [Fact]
    public async Task Con_stock_y_con_un_cliente_que_lo_adeuda_devuelve_422_con_los_dos_motivos()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 5), Movimiento(Entrega, 2, clienteId))).Debe(HttpStatusCode.OK);

        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId)))
            .Debe(HttpStatusCode.UnprocessableEntity, "ENV_CON_STOCK", "ENV_ADEUDADO_POR_CLIENTES");
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Envase WHERE Id = {EnvaseId} AND IsDeleted = 0", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Si_un_cliente_lo_adeuda_aunque_no_quede_stock_devuelve_422()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 2), Movimiento(Entrega, 2, clienteId))).Debe(HttpStatusCode.OK);

        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId)))
            .Debe(HttpStatusCode.UnprocessableEntity, "ENV_ADEUDADO_POR_CLIENTES");
    }

    [Fact]
    public async Task Con_stock_en_cero_y_sin_deudas_se_puede_dar_de_baja()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 2), Movimiento(Entrega, 2, clienteId), Movimiento(Devolucion, 2, clienteId), Movimiento(Entrega, 2)))
            .Debe(HttpStatusCode.OK);

        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId))).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task El_stock_de_una_sucursal_o_la_deuda_de_un_cliente_dados_de_baja_no_impiden_la_baja()
    {
        // Ya no existen para la API: ese stock y esa deuda no se pueden mover ni ver, así que no pueden trabar la baja.
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        await Api.EjecutarSqlAsync($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId, IsDeleted) VALUES ('S2', 'Sucursal cerrada', '0002', {Usuario}, 1);
            INSERT EnvaseStock(SucursalId, EnvaseId, Stock, CreateUserId) VALUES (SCOPE_IDENTITY(), {EnvaseId}, 5, {Usuario});
            UPDATE Cliente SET IsDeleted = 1 WHERE Id = {clienteId};
            INSERT ClienteEnvaseSaldo(ClienteId, EnvaseId, CantidadPrestada, CreateUserId) VALUES ({clienteId}, {EnvaseId}, 3, {Usuario});
            """, Ct);

        (await BorrarAsync(EnvaseId, await VersionAsync(EnvaseId))).Debe(HttpStatusCode.OK);
    }
}
