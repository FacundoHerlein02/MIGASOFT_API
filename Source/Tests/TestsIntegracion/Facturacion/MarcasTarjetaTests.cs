using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>ABM de marcas de tarjeta: descripción única y baja solo sin planes vigentes.</summary>
public class MarcasTarjetaTests(ApiFixture api) : PruebaFinanciacion(api)
{
    private Task<string> GuardadoAsync(int id) => Api.EscalarAsync<string>(
        $"SELECT CONCAT(Descripcion, '|', CAST(Activo AS int), '|', CAST(IsDeleted AS int)) FROM MarcaTarjeta WHERE Id = {id}", Ct);

    private Task<int> CantidadAsync() => Api.EscalarAsync<int>($"SELECT COUNT(*) FROM MarcaTarjeta WHERE Id > {UltimaMarcaSembrada}", Ct);

    [Fact]
    public async Task Alta_guarda_activa_y_recortada_con_su_autor_y_se_puede_leer()
    {
        var respuesta = (await AltaMarcaAsync(" Tuya ")).Debe(HttpStatusCode.Created);

        var marca = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK);
        marca.Id.ShouldBe(respuesta.Id);
        marca.Data.GetProperty("descripcion").GetString().ShouldBe("Tuya");
        marca.Data.GetProperty("activo").GetBoolean().ShouldBeTrue();
        marca.RowVersion.ShouldBe(await VersionAsync("MarcaTarjeta", respuesta.Id));
        (await GuardadoAsync(respuesta.Id)).ShouldBe("Tuya|1|0");
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM MarcaTarjeta WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_va_por_descripcion_y_trae_las_inactivas_solo_a_pedido()
    {
        (await ModificarMarcaAsync(await CrearMarcaAsync("Zeta"), "Zeta", activo: false)).Debe(HttpStatusCode.OK);
        (await BajaMarcaAsync(await CrearMarcaAsync("Yacaré"))).Debe(HttpStatusCode.OK);
        await CrearMarcaAsync("Aurora");

        (await DescripcionesAsync(RutaMarcas))
            .ShouldBe(["American Express", "Aurora", "Cabal", "Mastercard", "Naranja", "Visa"]);
        (await DescripcionesAsync(RutaMarcas + "?incluirInactivas=true"))
            .ShouldBe(["American Express", "Aurora", "Cabal", "Mastercard", "Naranja", "Visa", "Zeta"]);
    }

    [Fact]
    public async Task La_descripcion_no_se_repite_salvo_con_una_dada_de_baja()
    {
        var id = await CrearMarcaAsync("Tuya");

        (await AltaMarcaAsync("visa")).Debe(HttpStatusCode.Conflict, "FAC_MARCA_TARJETA_EN_USO");
        (await ModificarMarcaAsync(id, "VISA")).Debe(HttpStatusCode.Conflict, "FAC_MARCA_TARJETA_EN_USO");
        (await GuardadoAsync(id)).ShouldBe("Tuya|1|0");
        (await CantidadAsync()).ShouldBe(1);

        (await ModificarMarcaAsync(id, "TUYA", activo: false)).Debe(HttpStatusCode.OK);
        (await GuardadoAsync(id)).ShouldBe("TUYA|0|0");
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM MarcaTarjeta WHERE Id = {id} AND UpdatedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
        (await BajaMarcaAsync(id)).Debe(HttpStatusCode.OK);
        (await AltaMarcaAsync("Tuya")).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Un_alta_igual_a_otra_en_curso_recibe_409()
    {
        await ChocarConUnAltaEnCursoAsync(
            $"INSERT MarcaTarjeta(Descripcion, CreateUserId) VALUES ('Tuya', {Usuario})", RutaMarcas, new { descripcion = "Tuya" }, "FAC_MARCA_TARJETA_EN_USO");

        (await CantidadAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Datos_mal_formados_devuelven_400_con_el_campo_y_no_guardan()
    {
        var id = await CrearMarcaAsync("Tuya");

        foreach (var descripcion in new[] { "  ", new string('x', 51) })
        {
            CampoConError(await AltaMarcaAsync(descripcion)).ShouldBe("Descripcion");
            CampoConError(await ModificarMarcaAsync(id, descripcion)).ShouldBe("Descripcion");
        }
        CampoConError(await Api.PutAsync($"{RutaMarcas}/{id}", new { rowVersion = await VersionAsync("MarcaTarjeta", id), descripcion = "Otra" }, Ct))
            .ShouldBe("Activo");
        (await GuardadoAsync(id)).ShouldBe("Tuya|1|0");
        (await CantidadAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task No_se_da_de_baja_con_planes_vigentes_y_sin_ellos_si()
    {
        var id = await CrearMarcaAsync("Tuya");
        var plan = await CrearPlanAsync("Tuya 3", marcaTarjetaId: id);
        // Inactivo también cuenta: se puede reactivar.
        (await ModificarPlanAsync(plan, "Tuya 3", activo: false)).Debe(HttpStatusCode.OK);

        (await BajaMarcaAsync(id)).Debe(ReglaDeNegocio, "FAC_MARCA_TARJETA_CON_PLANES");
        (await GuardadoAsync(id)).ShouldBe("Tuya|1|0");

        (await BajaPlanAsync(plan)).Debe(HttpStatusCode.OK);
        (await BajaMarcaAsync(id)).Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>(
            $"SELECT DeletedUserId FROM MarcaTarjeta WHERE Id = {id} AND IsDeleted = 1 AND DeletedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Con_una_version_vieja_o_sin_ella_no_se_modifica_ni_se_da_de_baja()
    {
        var id = await CrearMarcaAsync("Tuya");
        var vieja = await VersionAsync("MarcaTarjeta", id);
        (await ModificarMarcaAsync(id, "Nueva")).Debe(HttpStatusCode.OK);

        (await Api.PutAsync($"{RutaMarcas}/{id}", new { rowVersion = vieja, descripcion = "Vieja", activo = true }, Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.DeleteAsync($"{RutaMarcas}/{id}?rowVersion={Uri.EscapeDataString(vieja)}", Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        CampoConError(await Api.PutAsync($"{RutaMarcas}/{id}", new { descripcion = "Sin", activo = true }, Ct)).ShouldBe("RowVersion");
        (await Api.DeleteAsync($"{RutaMarcas}/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await GuardadoAsync(id)).ShouldBe("Nueva|1|0");
    }

    [Fact]
    public async Task Una_inexistente_o_dada_de_baja_devuelve_404()
    {
        var deBaja = await CrearMarcaAsync("Tuya");
        (await BajaMarcaAsync(deBaja)).Debe(HttpStatusCode.OK);

        foreach (var id in new[] { Inexistente, deBaja })
        {
            (await Api.GetAsync($"{RutaMarcas}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "FAC_MARCA_TARJETA_NO_ENCONTRADA");
            (await ModificarMarcaAsync(id, "Visa")).Debe(HttpStatusCode.NotFound, "FAC_MARCA_TARJETA_NO_ENCONTRADA");
            (await BajaMarcaAsync(id)).Debe(HttpStatusCode.NotFound, "FAC_MARCA_TARJETA_NO_ENCONTRADA");
        }
    }
}
