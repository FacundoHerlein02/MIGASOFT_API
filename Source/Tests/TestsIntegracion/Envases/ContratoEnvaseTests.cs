using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Envases;

/// <summary>
/// Lo que la UI manda y recibe en envases: el usuario es obligatorio y queda en la auditoría,
/// las respuestas no exponen auditoría, y un movimiento sin cliente (null o 0) es un ajuste.
/// </summary>
public class ContratoEnvaseTests(ApiFixture api) : PruebaEnvase(api)
{
    private const string Ruta = "MIGASOFT/envases";
    private const int OtroUsuario = 2;

    private static readonly string[] CamposDeAuditoria =
        ["createUserId", "createdDateUtc", "updatedUserId", "updatedDateUtc", "isDeleted", "deletedUserId", "deletedDateUtc"];

    [Fact]
    public async Task Alta_y_modificacion_sin_usuario_devuelven_400()
    {
        (await Api.PostAsync(Ruta, new { codigo = "C12", descripcion = "Cajón" }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        var version = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK).RowVersion;
        (await Api.PutAsync($"{Ruta}/{EnvaseId}", new { codigo = "B20", descripcion = "X", rowVersion = version }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Envase", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Alta_y_modificacion_guardan_el_usuario_que_informa_la_UI()
    {
        var id = (await Api.PostAsync(Ruta, new { userId = Usuario, codigo = "C12", descripcion = "Cajón" }, Ct))
            .Debe(HttpStatusCode.Created).Id;
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM Envase WHERE Id = {id}", Ct)).ShouldBe(Usuario);

        var version = (await Api.GetAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.OK).RowVersion;
        (await Api.PutAsync($"{Ruta}/{id}", new { userId = OtroUsuario, codigo = "C12", descripcion = "Cajón 12", rowVersion = version }, Ct))
            .Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM Envase WHERE Id = {id}", Ct)).ShouldBe(OtroUsuario);
    }

    [Fact]
    public async Task Las_respuestas_de_envases_no_exponen_auditoria()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 5))).Debe(HttpStatusCode.OK);
        var movimientoId = await Api.EscalarAsync<int>("SELECT MAX(Id) FROM EnvaseKardex", Ct);

        var envase = (await Api.GetAsync($"{Ruta}/{EnvaseId}", Ct)).Debe(HttpStatusCode.OK).Data;
        var envases = (await Api.GetAsync(Ruta, Ct)).Debe(HttpStatusCode.OK).Data[0];
        var movimiento = (await Api.GetAsync($"MIGASOFT/envases/movimientos/{movimientoId}", Ct)).Debe(HttpStatusCode.OK).Data;
        var tipo = (await Api.GetAsync($"MIGASOFT/envases/tipos-movimiento/{Ingreso}", Ct)).Debe(HttpStatusCode.OK).Data;

        foreach (var respuesta in new[] { envase, envases, movimiento, tipo })
            foreach (var campo in CamposDeAuditoria)
                respuesta.TryGetProperty(campo, out _).ShouldBeFalse($"La respuesta expone '{campo}': {respuesta}");

        envase.GetProperty("codigo").GetString().ShouldBe("B20");
        tipo.GetProperty("impacto").GetString().ShouldBe("S");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Un_ajuste_sin_cliente_mueve_el_stock_y_se_guarda_sin_cliente(int? clienteId)
    {
        (await RegistrarAsync(Movimiento(Ingreso, 5, clienteId))).Debe(HttpStatusCode.OK);

        (await StockAsync()).ShouldBe(5);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM EnvaseKardex WHERE ClienteId IS NULL", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteEnvaseSaldo", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_cliente_negativo_lo_rechaza_FluentValidation()
    {
        (await RegistrarAsync(Movimiento(Ingreso, 5, clienteId: -1))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await MovimientosGuardadosAsync()).ShouldBe(0);
    }
}
