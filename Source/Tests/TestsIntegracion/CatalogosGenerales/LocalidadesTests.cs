using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CatalogosGenerales;

/// <summary>
/// ABM de localidades: nombre único dentro de su provincia (sin distinguir tildes ni mayúsculas), provincia fija desde
/// el alta y baja solo si ningún cliente vigente la usa.
/// </summary>
public class LocalidadesTests(ApiFixture api) : PruebaIntegracion(api)
{
    private const string Ruta = "MIGASOFT/localidades";

    private int _cordobaId;
    private int _saltaId;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _cordobaId = await Api.EscalarAsync<int>("SELECT Id FROM Provincia WHERE Codigo = '03'", Ct);
        _saltaId = await Api.EscalarAsync<int>("SELECT Id FROM Provincia WHERE Codigo = '16'", Ct);
    }

    private Task<RespuestaApi> AltaAsync(int provinciaId, string nombre) => Api.PostAsync(Ruta, new { provinciaId, nombre }, Ct);

    private async Task<int> CrearAsync(int provinciaId, string nombre) =>
        (await AltaAsync(provinciaId, nombre)).Debe(HttpStatusCode.Created).Id;

    private async Task<RespuestaApi> ModificarAsync(int id, string nombre, bool activo = true, string? rowVersion = null) =>
        await Api.PutAsync($"{Ruta}/{id}", new { rowVersion = rowVersion ?? await VersionAsync("Localidad", id), nombre, activo }, Ct);

    private async Task<RespuestaApi> BajaAsync(int id, string? rowVersion = null) => await Api.DeleteAsync(
        $"{Ruta}/{id}?rowVersion={Uri.EscapeDataString(rowVersion ?? await VersionAsync("Localidad", id))}", Ct);

    private async Task<string?[]> NombresAsync(int provinciaId, string filtro = "") =>
        [.. (await Api.GetAsync($"MIGASOFT/provincias/{provinciaId}/localidades{filtro}", Ct)).Debe(HttpStatusCode.OK).Data
            .EnumerateArray().Select(l => l.GetProperty("nombre").GetString())];

    [Fact]
    public async Task Alta_guarda_sin_espacios_sobrantes_activa_con_su_autor_y_se_puede_leer()
    {
        var respuesta = (await AltaAsync(_cordobaId, " Villa María ")).Debe(HttpStatusCode.Created);

        var localidad = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        localidad.GetProperty("id").GetInt32().ShouldBe(respuesta.Id);
        localidad.GetProperty("provinciaId").GetInt32().ShouldBe(_cordobaId);
        localidad.GetProperty("nombre").GetString().ShouldBe("Villa María");
        localidad.GetProperty("activo").GetBoolean().ShouldBeTrue();
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM Localidad WHERE Id = {respuesta.Id} AND Activo = 1", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_trae_solo_las_de_la_provincia_por_nombre_y_las_inactivas_a_pedido()
    {
        await CrearAsync(_cordobaId, "Villa María");
        await CrearAsync(_cordobaId, "Bell Ville");
        await CrearAsync(_saltaId, "Cafayate");
        (await ModificarAsync(await CrearAsync(_cordobaId, "Laboulaye"), "Laboulaye", activo: false)).Debe(HttpStatusCode.OK);
        (await BajaAsync(await CrearAsync(_cordobaId, "Arroyito"))).Debe(HttpStatusCode.OK);

        (await NombresAsync(_cordobaId)).ShouldBe(["Bell Ville", "Villa María"]);
        (await NombresAsync(_cordobaId, "?incluirInactivas=true")).ShouldBe(["Bell Ville", "Laboulaye", "Villa María"]);
        (await NombresAsync(Inexistente)).ShouldBeEmpty();
    }

    [Fact]
    public async Task El_nombre_no_se_repite_en_la_provincia_aunque_cambien_tildes_o_mayusculas()
    {
        await CrearAsync(_cordobaId, "Villa María");

        (await AltaAsync(_cordobaId, "VILLA MARIA")).Debe(HttpStatusCode.Conflict, "CAT_LOCALIDAD_DUPLICADA");
        (await AltaAsync(_saltaId, "Villa María")).Debe(HttpStatusCode.Created);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Localidad WHERE ProvinciaId = {_cordobaId}", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Con_una_provincia_inexistente_o_dada_de_baja_devuelve_400_y_no_guarda() =>
        await ConFilasTemporalesAsync(
            $"INSERT Provincia(Codigo, Nombre, CreateUserId, IsDeleted) VALUES ('99', 'De baja', {Usuario}, 1);",
            "DELETE Provincia WHERE Codigo = '99';",
            async () =>
            {
                var deBaja = await Api.EscalarAsync<int>("SELECT Id FROM Provincia WHERE Codigo = '99'", Ct);

                foreach (var provinciaId in new[] { Inexistente, deBaja })
                    (await AltaAsync(provinciaId, "Villa María")).Debe(HttpStatusCode.BadRequest, "CAT_REFERENCIA_INEXISTENTE");

                (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Localidad WHERE Nombre = 'Villa María'", Ct)).ShouldBe(0);
            });

    [Fact]
    public async Task Datos_mal_formados_devuelven_400()
    {
        (await AltaAsync(0, "Villa María")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AltaAsync(_cordobaId, "  ")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AltaAsync(_cordobaId, new string('x', 81))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await ModificarAsync(Catalogos.LocalidadId, "")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await ModificarAsync(Catalogos.LocalidadId, new string('x', 81))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        // Sin "activo" no se adivina: tomarlo como false la sacaría de las listas sin que nadie lo pida.
        (await Api.PutAsync($"{Ruta}/{Catalogos.LocalidadId}",
            new { rowVersion = await VersionAsync("Localidad", Catalogos.LocalidadId), nombre = "X" }, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
    }

    [Fact]
    public async Task Con_una_version_vieja_o_sin_ella_no_se_modifica_ni_se_da_de_baja()
    {
        var id = Catalogos.LocalidadId;
        var vieja = (await Api.GetAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.OK).Data.GetProperty("rowVersion").GetString()!;
        var nueva = (await ModificarAsync(id, "Nueva", rowVersion: vieja)).Debe(HttpStatusCode.OK).Data.GetProperty("rowVersion").GetString();
        nueva.ShouldBe(await VersionAsync("Localidad", id));

        (await ModificarAsync(id, "Vieja", rowVersion: vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await BajaAsync(id, vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.PutAsync($"{Ruta}/{id}", new { nombre = "Sin", activo = true }, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await Api.DeleteAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await Api.EscalarAsync<string>($"SELECT Nombre FROM Localidad WHERE Id = {id} AND IsDeleted = 0", Ct)).ShouldBe("Nueva");
    }

    [Fact]
    public async Task Modificar_corrige_el_nombre_y_guarda_quien_lo_hizo()
    {
        var id = await CrearAsync(_cordobaId, "Vila Maria");

        // Es ella misma: agregarle la tilde a su propio nombre no es un duplicado.
        (await ModificarAsync(id, "Villa Maria")).Debe(HttpStatusCode.OK);
        var data = (await ModificarAsync(id, "Villa María")).Debe(HttpStatusCode.OK).Data;

        data.GetProperty("nombre").GetString().ShouldBe("Villa María");
        data.GetProperty("provinciaId").GetInt32().ShouldBe(_cordobaId);
        (await Api.EscalarAsync<string>($"SELECT Nombre FROM Localidad WHERE Id = {id} AND UpdatedUserId = {Operador}", Ct)).ShouldBe("Villa María");
    }

    [Fact]
    public async Task Modificar_con_el_nombre_de_otra_de_la_misma_provincia_devuelve_409()
    {
        await CrearAsync(_cordobaId, "Villa María");
        await CrearAsync(_saltaId, "Cafayate");
        var id = await CrearAsync(_cordobaId, "Bell Ville");

        (await ModificarAsync(id, "villa maria")).Debe(HttpStatusCode.Conflict, "CAT_LOCALIDAD_DUPLICADA");
        (await Api.EscalarAsync<string>($"SELECT Nombre FROM Localidad WHERE Id = {id}", Ct)).ShouldBe("Bell Ville");
        (await ModificarAsync(id, "Cafayate")).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task La_que_usa_un_cliente_vigente_no_se_da_de_baja_y_despues_de_borrarlo_si()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");

        (await BajaAsync(Catalogos.LocalidadId)).Debe(HttpStatusCode.UnprocessableEntity, "CAT_LOCALIDAD_EN_USO");
        (await Api.GetAsync($"{Ruta}/{Catalogos.LocalidadId}", Ct)).Debe(HttpStatusCode.OK);

        await BorrarClienteEnLaBaseAsync(clienteId);
        (await BajaAsync(Catalogos.LocalidadId)).Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>(
            $"SELECT DeletedUserId FROM Localidad WHERE Id = {Catalogos.LocalidadId} AND IsDeleted = 1 AND DeletedDateUtc IS NOT NULL", Ct))
            .ShouldBe(Operador);
    }

    [Fact]
    public async Task Una_direccion_dada_de_baja_no_cuenta_como_uso()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");
        await Api.EjecutarSqlAsync($"UPDATE ClienteDireccion SET IsDeleted = 1 WHERE ClienteId = {clienteId}", Ct);

        (await BajaAsync(Catalogos.LocalidadId)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Una_localidad_inexistente_o_dada_de_baja_devuelve_404()
    {
        (await BajaAsync(Catalogos.LocalidadId)).Debe(HttpStatusCode.OK);

        foreach (var id in new[] { Inexistente, Catalogos.LocalidadId })
        {
            (await Api.GetAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "CAT_LOCALIDAD_NO_ENCONTRADA");
            (await ModificarAsync(id, "Otra")).Debe(HttpStatusCode.NotFound, "CAT_LOCALIDAD_NO_ENCONTRADA");
            (await BajaAsync(id)).Debe(HttpStatusCode.NotFound, "CAT_LOCALIDAD_NO_ENCONTRADA");
        }
    }
}
