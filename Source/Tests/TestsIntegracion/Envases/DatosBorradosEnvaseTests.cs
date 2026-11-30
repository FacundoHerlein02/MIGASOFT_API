using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>
/// Códigos únicos y datos dados de baja en envases: un envase, una sucursal, un cliente o un tipo de movimiento borrados
/// no se muestran ni se pueden usar.
/// </summary>
public class DatosBorradosEnvaseTests(ApiFixture api) : PruebaEnvase(api)
{
    private const string Ruta = "MIGASOFT/envases";

    private Task BorrarEnvaseEnLaBaseAsync(int envaseId) =>
        Api.EjecutarSqlAsync($"UPDATE Envase SET IsDeleted = 1, DeletedUserId = {Usuario}, DeletedDateUtc = SYSUTCDATETIME() WHERE Id = {envaseId}", Ct);

    [Fact]
    public async Task Alta_con_un_codigo_que_ya_existe_devuelve_409()
    {
        (await Api.PostAsync(Ruta, new { userId = Usuario, codigo = "B20", descripcion = "Repetido" }, Ct))
            .Debe(HttpStatusCode.Conflict, "ENV_CODIGO_DUPLICADO");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Envase", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Alta_compara_el_codigo_sin_espacios()
    {
        (await Api.PostAsync(Ruta, new { userId = Usuario, codigo = " B20 ", descripcion = "Repetido" }, Ct))
            .Debe(HttpStatusCode.Conflict, "ENV_CODIGO_DUPLICADO");
    }

    [Fact]
    public async Task Modificacion_al_codigo_de_otro_envase_devuelve_409()
    {
        var otroId = await CrearEnvaseAsync("C12", "Cajón 12");
        var version = (await Api.GetAsync($"{Ruta}/{otroId}", Ct)).Debe(HttpStatusCode.OK).RowVersion;

        (await Api.PutAsync($"{Ruta}/{otroId}", new { userId = Usuario, codigo = "B20", descripcion = "Cajón 12", rowVersion = version }, Ct))
            .Debe(HttpStatusCode.Conflict, "ENV_CODIGO_DUPLICADO");
    }

    [Fact]
    public async Task Modificar_un_envase_manteniendo_su_propio_codigo_no_es_duplicado()
    {
        var version = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK).RowVersion;

        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { userId = Usuario, codigo = "B20", descripcion = "Otra", rowVersion = version }, Ct))
            .Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_envase_borrado_no_se_muestra_ni_se_puede_modificar()
    {
        var version = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK).RowVersion;
        await BorrarEnvaseEnLaBaseAsync(EnvaseId);

        (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.NotFound, "ENV_NO_ENCONTRADO");
        (await Api.GetAsync(Ruta, Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await Api.GetAsync($"{Ruta}/buscar?q=B20&limite=10", Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { userId = Usuario, codigo = "B20", descripcion = "X", rowVersion = version }, Ct))
            .Debe(HttpStatusCode.NotFound, "ENV_NO_ENCONTRADO");
    }

    [Fact]
    public async Task El_codigo_de_un_envase_borrado_se_puede_reusar()
    {
        await BorrarEnvaseEnLaBaseAsync(EnvaseId);

        await CrearEnvaseAsync("B20", "Bidón nuevo");
    }

    [Fact]
    public async Task El_stock_no_muestra_envases_borrados()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 5))).Debe(HttpStatusCode.OK);
        await BorrarEnvaseEnLaBaseAsync(EnvaseId);

        (await Api.GetAsync($"{Ruta}/stock", Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Movimiento_con_envase_sucursal_y_cliente_inexistentes_devuelve_los_tres_errores()
    {
        var respuesta = (await RegistrarAsync(new
        {
            clienteId = Inexistente, envaseId = Inexistente, sucursalId = Inexistente, tipoMovimientoId = Ingreso,
            fechaMovimiento = DateTime.Today.AddDays(-1), cantidad = 1
        })).Debe(HttpStatusCode.BadRequest);

        respuesta.Codigos.ShouldBe(["ENV_REFERENCIA_INEXISTENTE", "ENV_REFERENCIA_INEXISTENTE", "ENV_REFERENCIA_INEXISTENTE"], respuesta.ToString());
        (await MovimientosGuardadosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Movimiento_con_envase_o_cliente_borrados_devuelve_400()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        (await RegistrarAsync(Movimiento(Ingreso, 10))).Debe(HttpStatusCode.OK);
        await BorrarClienteEnLaBaseAsync(clienteId);

        (await RegistrarAsync(Movimiento(Entrega, 1, clienteId))).Debe(HttpStatusCode.BadRequest, "ENV_REFERENCIA_INEXISTENTE");

        await BorrarEnvaseEnLaBaseAsync(EnvaseId);
        (await RegistrarAsync(Movimiento(Ingreso, 1))).Debe(HttpStatusCode.BadRequest, "ENV_REFERENCIA_INEXISTENTE");
    }

    [Fact]
    public async Task Un_tipo_de_movimiento_borrado_no_se_muestra_ni_se_puede_usar()
    {
        await Api.EjecutarSqlAsync($"UPDATE EnvaseKardexTipoMov SET IsDeleted = 1 WHERE Id = '{Devolucion}'", Ct);

        (await Api.GetAsync($"MIGASOFT/envases/tipos-movimiento/{Devolucion}", Ct))
            .Debe(HttpStatusCode.NotFound, "ENV_TIPO_MOV_NO_ENCONTRADO");
        (await Api.GetAsync("MIGASOFT/envases/tipos-movimiento", Ct)).Debe(HttpStatusCode.OK)
            .Data.GetArrayLength().ShouldBe(2);
        (await RegistrarAsync(Movimiento(Devolucion, 1))).Debe(HttpStatusCode.UnprocessableEntity, "ENV_TIPO_MOV_IMPACTO_INVALIDO");
    }
}
