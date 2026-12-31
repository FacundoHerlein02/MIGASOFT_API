using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// ABM de planes: propio hay uno por cantidad de cuotas, de una tarjeta varios, y después del alta no cambian ni la tarjeta,
/// ni las cuotas, ni el interés.
/// </summary>
public class PlanesFinanciacionTests(ApiFixture api) : PruebaFinanciacion(api)
{
    private const string PlanBase = "Cuenta Corriente 1 cuota sin interes";

    private Task<string> GuardadoAsync(int id) => Api.EscalarAsync<string>($"""
        SELECT CONCAT(Descripcion, '|', ISNULL(MarcaTarjetaId, 0), '|', CantidadCuotas, '|', Coeficiente, '|', MesesPrimerVencimiento, '|',
            MesesEntreVencimientos, '|', CAST(Activo AS int), '|', CAST(IsDeleted AS int)) FROM PlanFinanciacion WHERE Id = {id}
        """, Ct);

    private Task<int> CantidadAsync() => Api.EscalarAsync<int>($"SELECT COUNT(*) FROM PlanFinanciacion WHERE Id > {PlanBaseId}", Ct);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Alta_de_un_plan_propio_o_de_tarjeta_queda_mensual_y_se_puede_leer(bool conTarjeta)
    {
        int? marcaId = conTarjeta ? await CrearMarcaAsync("Tuya") : null;

        var respuesta = (await AltaPlanAsync(" Tres cuotas ", 3, 1.153246m, marcaId)).Debe(HttpStatusCode.Created);

        var plan = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK);
        plan.Id.ShouldBe(respuesta.Id);
        plan.Data.GetProperty("descripcion").GetString().ShouldBe("Tres cuotas");
        plan.Data.GetProperty("marcaTarjetaId").Deserialize<int?>().ShouldBe(marcaId);
        plan.Data.GetProperty("cantidadCuotas").GetInt32().ShouldBe(3);
        plan.Data.GetProperty("coeficiente").GetDecimal().ShouldBe(1.153246m);
        plan.Data.GetProperty("activo").GetBoolean().ShouldBeTrue();
        plan.RowVersion.ShouldBe(await VersionAsync("PlanFinanciacion", respuesta.Id));
        (await GuardadoAsync(respuesta.Id)).ShouldBe($"Tres cuotas|{marcaId ?? 0}|3|1.153246|1|1|1|0");
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM PlanFinanciacion WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_trae_primero_los_propios_y_solo_los_que_se_pueden_usar()
    {
        var zeta = await CrearMarcaAsync("Zeta");
        var aurora = await CrearMarcaAsync("Aurora");
        var apagada = await CrearMarcaAsync("Apagada");
        await CrearPlanAsync("Zeta 3", 3, zeta);
        await CrearPlanAsync("Aurora 12", 12, aurora);
        await CrearPlanAsync("Aurora 6", 6, aurora);
        await CrearPlanAsync("Propio 6", 6);
        await CrearPlanAsync("Apagada 3", 3, apagada);
        (await ModificarPlanAsync(await CrearPlanAsync("Propio 9", 9), "Propio 9", activo: false)).Debe(HttpStatusCode.OK);
        (await BajaPlanAsync(await CrearPlanAsync("Propio 10", 10))).Debe(HttpStatusCode.OK);
        (await ModificarMarcaAsync(apagada, "Apagada", activo: false)).Debe(HttpStatusCode.OK);

        (await DescripcionesAsync(RutaPlanes)).ShouldBe([PlanBase, "Propio 6", "Aurora 6", "Aurora 12", "Zeta 3"]);
        (await DescripcionesAsync(RutaPlanes + "?incluirInactivos=true"))
            .ShouldBe([PlanBase, "Propio 6", "Propio 9", "Apagada 3", "Aurora 6", "Aurora 12", "Zeta 3"]);
    }

    [Fact]
    public async Task Propio_hay_uno_por_cantidad_de_cuotas_y_al_darlo_de_baja_se_carga_otro_interes()
    {
        var id = await CrearPlanAsync("Propio 3");
        (await ModificarPlanAsync(id, "Propio 3", activo: false)).Debe(HttpStatusCode.OK);

        (await AltaPlanAsync("Propio 3 nuevo", 3, 1.3m)).Debe(HttpStatusCode.Conflict, "FAC_PLAN_CUOTAS_EN_USO");
        (await AltaPlanAsync("Otro de una", 1)).Debe(HttpStatusCode.Conflict, "FAC_PLAN_CUOTAS_EN_USO");
        (await CantidadAsync()).ShouldBe(1);

        (await BajaPlanAsync(id)).Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>(
            $"SELECT DeletedUserId FROM PlanFinanciacion WHERE Id = {id} AND IsDeleted = 1 AND DeletedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
        (await AltaPlanAsync("Propio 3", 3, 1.3m)).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task De_una_tarjeta_puede_haber_varios_con_las_mismas_cuotas_y_no_chocan_con_el_propio()
    {
        var marca = await CrearMarcaAsync("Tuya");
        await CrearPlanAsync("Propio 3");

        await CrearPlanAsync("Tuya 3", 3, marca);
        await CrearPlanAsync("Tuya 3 promo", 3, marca);

        (await CantidadAsync()).ShouldBe(3);
    }

    [Fact]
    public async Task La_descripcion_no_se_repite()
    {
        var id = await CrearPlanAsync("Propio 3");
        await CrearPlanAsync("Propio 6", 6);

        (await AltaPlanAsync("PROPIO 6", 9)).Debe(HttpStatusCode.Conflict, "FAC_PLAN_DESCRIPCION_EN_USO");
        (await ModificarPlanAsync(id, "propio 6")).Debe(HttpStatusCode.Conflict, "FAC_PLAN_DESCRIPCION_EN_USO");

        (await GuardadoAsync(id)).ShouldBe("Propio 3|0|3|1.150000|1|1|1|0");
        (await CantidadAsync()).ShouldBe(2);
    }

    [Theory]
    [InlineData("Uno", 9, "FAC_PLAN_DESCRIPCION_EN_USO")]
    [InlineData("Otro", 3, "FAC_PLAN_CUOTAS_EN_USO")]
    public async Task Un_alta_que_choca_con_otra_en_curso_recibe_409(string descripcion, int cantidadCuotas, string error)
    {
        await ChocarConUnAltaEnCursoAsync($"INSERT PlanFinanciacion(Descripcion, CantidadCuotas, CreateUserId) VALUES ('Uno', 3, {Usuario})",
            RutaPlanes, new { descripcion, cantidadCuotas, coeficiente = 1.2 }, error);

        (await CantidadAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Despues_del_alta_no_cambian_la_tarjeta_las_cuotas_ni_el_interes()
    {
        var marca = await CrearMarcaAsync("Tuya");
        var id = await CrearPlanAsync("Propio 3");

        var respuesta = (await Api.PutAsync($"{RutaPlanes}/{id}", new
        {
            rowVersion = await VersionAsync("PlanFinanciacion", id),
            descripcion = " Renombrado ",
            activo = false,
            marcaTarjetaId = marca,
            cantidadCuotas = 12,
            coeficiente = 2
        }, Ct)).Debe(HttpStatusCode.OK);

        respuesta.Data.GetProperty("coeficiente").GetDecimal().ShouldBe(1.15m);
        (await GuardadoAsync(id)).ShouldBe("Renombrado|0|3|1.150000|1|1|0|0");
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM PlanFinanciacion WHERE Id = {id} AND UpdatedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task No_se_carga_con_una_tarjeta_inexistente_inactiva_o_dada_de_baja()
    {
        var inactiva = await CrearMarcaAsync("Inactiva");
        (await ModificarMarcaAsync(inactiva, "Inactiva", activo: false)).Debe(HttpStatusCode.OK);
        var deBaja = await CrearMarcaAsync("Baja");
        (await BajaMarcaAsync(deBaja)).Debe(HttpStatusCode.OK);

        foreach (var marca in new[] { Inexistente, inactiva, deBaja })
            (await AltaPlanAsync("Plan", marcaTarjetaId: marca)).Debe(HttpStatusCode.BadRequest, "FAC_REFERENCIA_INEXISTENTE");

        (await CantidadAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData("  ", 3, 1.15, "Descripcion")]
    [InlineData("LARGA", 3, 1.15, "Descripcion")]
    [InlineData("Plan", 0, 1.15, "CantidadCuotas")]
    [InlineData("Plan", 61, 1.15, "CantidadCuotas")]
    [InlineData("Plan", 65539, 1.15, "CantidadCuotas")]
    [InlineData("Plan", 3, null, "Coeficiente")]
    [InlineData("Plan", 3, 0.99, "Coeficiente")]
    [InlineData("Plan", 3, 15.0, "Coeficiente")]
    [InlineData("Plan", 3, 1.1234567, "Coeficiente")]
    public async Task Un_alta_mal_formada_devuelve_400_con_el_campo_y_no_guarda(string descripcion, int cuotas, double? coeficiente, string campo)
    {
        var respuesta = await AltaPlanAsync(descripcion == "LARGA" ? new string('x', 81) : descripcion, cuotas, (decimal?)coeficiente);

        CampoConError(respuesta).ShouldBe(campo);
        (await CantidadAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData(2, 1.0)]
    [InlineData(60, 10.0)]
    public async Task Los_extremos_validos_se_guardan(int cuotas, double coeficiente) =>
        (await AltaPlanAsync("Extremo", cuotas, (decimal)coeficiente)).Debe(HttpStatusCode.Created);

    [Fact]
    public async Task Una_modificacion_mal_formada_o_con_otra_version_no_cambia_nada()
    {
        var id = await CrearPlanAsync("Propio 3");
        var vieja = await VersionAsync("PlanFinanciacion", id);
        (await ModificarPlanAsync(id, "Nuevo")).Debe(HttpStatusCode.OK);
        var version = await VersionAsync("PlanFinanciacion", id);

        (await Api.PutAsync($"{RutaPlanes}/{id}", new { rowVersion = vieja, descripcion = "Vieja", activo = true }, Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.DeleteAsync($"{RutaPlanes}/{id}?rowVersion={Uri.EscapeDataString(vieja)}", Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        CampoConError(await Api.PutAsync($"{RutaPlanes}/{id}", new { descripcion = "Sin", activo = true }, Ct)).ShouldBe("RowVersion");
        CampoConError(await Api.PutAsync($"{RutaPlanes}/{id}", new { rowVersion = version, descripcion = "Sin" }, Ct)).ShouldBe("Activo");
        CampoConError(await Api.PutAsync($"{RutaPlanes}/{id}", new { rowVersion = version, descripcion = new string('x', 81), activo = true }, Ct))
            .ShouldBe("Descripcion");
        (await Api.DeleteAsync($"{RutaPlanes}/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await GuardadoAsync(id)).ShouldBe("Nuevo|0|3|1.150000|1|1|1|0");
    }

    [Fact]
    public async Task Uno_inexistente_o_dado_de_baja_devuelve_404()
    {
        var deBaja = await CrearPlanAsync("Propio 3");
        (await BajaPlanAsync(deBaja)).Debe(HttpStatusCode.OK);

        foreach (var id in new[] { Inexistente, deBaja })
        {
            (await Api.GetAsync($"{RutaPlanes}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "FAC_PLAN_NO_ENCONTRADO");
            (await ModificarPlanAsync(id, PlanBase)).Debe(HttpStatusCode.NotFound, "FAC_PLAN_NO_ENCONTRADO");
            (await BajaPlanAsync(id)).Debe(HttpStatusCode.NotFound, "FAC_PLAN_NO_ENCONTRADO");
        }
    }
}
