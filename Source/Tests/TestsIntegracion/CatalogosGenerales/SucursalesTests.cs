using System.Net;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CatalogosGenerales;

/// <summary>
/// ABM de sucursales: código y descripción únicos entre las vigentes, prefijo único para siempre y fijo desde que
/// numeró un documento, y baja solo sin stock. La sucursal S1 (prefijo 0001) viene de los catálogos de prueba.
/// </summary>
public class SucursalesTests(ApiFixture api) : PruebaArticulo(api)
{
    private const string RutaSucursales = "MIGASOFT/sucursales";
    private const HttpStatusCode ReglaDeNegocio = HttpStatusCode.UnprocessableEntity;

    private Task<RespuestaApi> AltaSucursalAsync(string codigo, string descripcion, string prefijo) =>
        Api.PostAsync(RutaSucursales, new { codigo, descripcion, prefijo }, Ct);

    private async Task<RespuestaApi> ModificarSucursalAsync(int id, string codigo, string descripcion, string prefijo, string? rowVersion = null) =>
        await Api.PutAsync($"{RutaSucursales}/{id}",
            new { rowVersion = rowVersion ?? await VersionAsync("Sucursal", id), codigo, descripcion, prefijo }, Ct);

    private async Task<RespuestaApi> BajaSucursalAsync(int id, string? rowVersion = null) => await Api.DeleteAsync(
        $"{RutaSucursales}/{id}?rowVersion={Uri.EscapeDataString(rowVersion ?? await VersionAsync("Sucursal", id))}", Ct);

    private async Task<string> GuardadaAsync(int id) => await Api.EscalarAsync<string>(
        $"SELECT Codigo + '|' + Descripcion + '|' + Prefijo + '|' + CAST(IsDeleted AS varchar) FROM Sucursal WHERE Id = {id}", Ct);

    private Task DarDeBajaEnLaBaseAsync(int id) => Api.EjecutarSqlAsync(
        $"UPDATE Sucursal SET IsDeleted = 1, DeletedUserId = {Usuario}, DeletedDateUtc = SYSUTCDATETIME() WHERE Id = {id}", Ct);

    [Fact]
    public async Task Alta_guarda_sin_espacios_sobrantes_con_su_autor_y_se_puede_leer()
    {
        var respuesta = (await AltaSucursalAsync(" CENTRO ", " Casa central ", "0002")).Debe(HttpStatusCode.Created);

        var sucursal = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        sucursal.GetProperty("id").GetInt32().ShouldBe(respuesta.Id);
        sucursal.GetProperty("codigo").GetString().ShouldBe("CENTRO");
        sucursal.GetProperty("descripcion").GetString().ShouldBe("Casa central");
        sucursal.GetProperty("prefijo").GetString().ShouldBe("0002");
        (await GuardadaAsync(respuesta.Id)).ShouldBe("CENTRO|Casa central|0002|0");
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM Sucursal WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_trae_las_vigentes_por_codigo()
    {
        await CrearSucursalAsync("B", "0002");
        await CrearSucursalAsync("A", "0003");
        await DarDeBajaEnLaBaseAsync(await CrearSucursalAsync("C", "0004"));

        var lista = (await Api.GetAsync(RutaSucursales, Ct)).Debe(HttpStatusCode.OK).Data;

        lista.EnumerateArray().Select(s => s.GetProperty("codigo").GetString()).ShouldBe(["A", "B", "S1"]);
        lista[0].GetProperty("prefijo").GetString().ShouldBe("0003");
    }

    [Fact]
    public async Task Alta_que_repite_codigo_descripcion_y_prefijo_devuelve_los_tres_errores_y_no_guarda()
    {
        (await AltaSucursalAsync("s1", "SUCURSAL DE PRUEBA", "0001")).Debe(HttpStatusCode.Conflict,
            "CAT_SUCURSAL_CODIGO_EN_USO", "CAT_SUCURSAL_DESCRIPCION_EN_USO", "CAT_SUCURSAL_PREFIJO_EN_USO");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Sucursal", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task De_una_sucursal_dada_de_baja_se_reutilizan_el_codigo_y_la_descripcion_pero_nunca_el_prefijo()
    {
        await DarDeBajaEnLaBaseAsync(await CrearSucursalAsync("S2", "0002"));

        (await AltaSucursalAsync("S2", "Sucursal S2", "0002")).Debe(HttpStatusCode.Conflict, "CAT_SUCURSAL_PREFIJO_EN_USO");
        (await AltaSucursalAsync("S2", "Sucursal S2", "0003")).Debe(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("", "Norte", "0002", "Codigo")]
    [InlineData("12345678901", "Norte", "0002", "Codigo")]
    [InlineData("N", "   ", "0002", "Descripcion")]
    [InlineData("N", "Norte", "", "Prefijo")]
    [InlineData("N", "Norte", "00-2", "Prefijo")]
    [InlineData("N", "Norte", "ab", "Prefijo")]
    [InlineData("N", "Norte", "12345678901", "Prefijo")]
    public async Task Datos_mal_formados_devuelven_400_con_el_campo(string codigo, string descripcion, string prefijo, string campo)
    {
        var alta = (await AltaSucursalAsync(codigo, descripcion, prefijo)).Debe(HttpStatusCode.BadRequest);
        var modificacion = (await ModificarSucursalAsync(Catalogos.SucursalId, codigo, descripcion, prefijo)).Debe(HttpStatusCode.BadRequest);

        foreach (var respuesta in new[] { alta, modificacion })
        {
            respuesta.Codigos.ShouldAllBe(c => c == "GEN_SOLICITUD_INVALIDA");
            respuesta.Cuerpo.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("field").GetString())
                .Distinct().ShouldBe([campo]);
        }
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldBe("S1|Sucursal de prueba|0001|0");
    }

    [Fact]
    public async Task Descripcion_de_mas_de_150_caracteres_devuelve_400() =>
        (await AltaSucursalAsync("N", new string('x', 151), "0002")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

    [Fact]
    public async Task Sin_documentos_se_cambia_todo_incluido_el_prefijo_y_queda_quien_lo_hizo()
    {
        var data = (await ModificarSucursalAsync(Catalogos.SucursalId, "CEN", "Central", "0009")).Debe(HttpStatusCode.OK).Data;

        data.GetProperty("prefijo").GetString().ShouldBe("0009");
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldBe("CEN|Central|0009|0");
        (await Api.EscalarAsync<int>(
            $"SELECT UpdatedUserId FROM Sucursal WHERE Id = {Catalogos.SucursalId} AND UpdatedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Con_documentos_emitidos_el_prefijo_no_cambia_pero_el_resto_si()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 1)])).Debe(HttpStatusCode.Created);

        (await ModificarSucursalAsync(Catalogos.SucursalId, "CEN", "Central", "0009")).Debe(ReglaDeNegocio, "CAT_SUCURSAL_PREFIJO_USADO");
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldBe("S1|Sucursal de prueba|0001|0");

        (await ModificarSucursalAsync(Catalogos.SucursalId, "CEN", "Central", "0001")).Debe(HttpStatusCode.OK);
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldBe("CEN|Central|0001|0");
    }

    [Fact]
    public async Task No_se_puede_tomar_un_prefijo_con_el_que_ya_numero_otra_sucursal()
    {
        // La serie quedó con 0001 aunque la sucursal ya no lo tenga: reutilizarlo repetiría números de documento.
        await CrearDocumentoDeStockAsync();
        await Api.EjecutarSqlAsync($"UPDATE Sucursal SET Prefijo = '0009' WHERE Id = {Catalogos.SucursalId}", Ct);

        (await AltaSucursalAsync("N", "Norte", "0001")).Debe(HttpStatusCode.Conflict, "CAT_SUCURSAL_PREFIJO_EN_USO");
    }

    [Fact]
    public async Task Modificar_con_datos_de_otra_sucursal_devuelve_409_y_con_los_propios_no()
    {
        var norte = await CrearSucursalAsync("N", "0002");

        (await ModificarSucursalAsync(norte, "S1", "Sucursal de prueba", "0001")).Debe(HttpStatusCode.Conflict,
            "CAT_SUCURSAL_CODIGO_EN_USO", "CAT_SUCURSAL_DESCRIPCION_EN_USO", "CAT_SUCURSAL_PREFIJO_EN_USO");
        (await GuardadaAsync(norte)).ShouldBe("N|Sucursal N|0002|0");
        (await ModificarSucursalAsync(norte, "N", "Sucursal N", "0002")).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Con_una_version_vieja_o_sin_ella_no_se_modifica_ni_se_da_de_baja()
    {
        var vieja = (await Api.GetAsync($"{RutaSucursales}/{Catalogos.SucursalId}", Ct)).Debe(HttpStatusCode.OK).Data
            .GetProperty("rowVersion").GetString()!;
        var nueva = (await ModificarSucursalAsync(Catalogos.SucursalId, "CEN", "Central", "0001", vieja)).Debe(HttpStatusCode.OK).Data
            .GetProperty("rowVersion").GetString();
        nueva.ShouldBe(await VersionAsync("Sucursal", Catalogos.SucursalId));

        (await ModificarSucursalAsync(Catalogos.SucursalId, "VIE", "Vieja", "0001", vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await BajaSucursalAsync(Catalogos.SucursalId, vieja)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.PutAsync($"{RutaSucursales}/{Catalogos.SucursalId}", new { codigo = "X", descripcion = "X", prefijo = "0001" }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await Api.DeleteAsync($"{RutaSucursales}/{Catalogos.SucursalId}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await GuardadaAsync(Catalogos.SucursalId)).ShouldBe("CEN|Central|0001|0");
    }

    [Fact]
    public async Task Baja_deja_de_mostrarla_y_guarda_quien_la_dio()
    {
        (await BajaSucursalAsync(Catalogos.SucursalId)).Debe(HttpStatusCode.OK);

        (await Api.GetAsync($"{RutaSucursales}/{Catalogos.SucursalId}", Ct)).Debe(HttpStatusCode.NotFound, "CAT_SUCURSAL_NO_ENCONTRADA");
        (await Api.GetAsync(RutaSucursales, Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await Api.EscalarAsync<int>(
            $"SELECT DeletedUserId FROM Sucursal WHERE Id = {Catalogos.SucursalId} AND IsDeleted = 1 AND DeletedDateUtc IS NOT NULL", Ct))
            .ShouldBe(Operador);
    }

    [Fact]
    public async Task Con_stock_de_articulos_no_se_da_de_baja_y_sin_el_si()
    {
        var pan = await CrearArticuloAsync("PAN01");
        (await AjusteAsync(AjusteIngresoId, [Linea(pan, 2)])).Debe(HttpStatusCode.Created);

        (await BajaSucursalAsync(Catalogos.SucursalId)).Debe(ReglaDeNegocio, "CAT_SUCURSAL_CON_STOCK");
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldEndWith("|0");

        (await AjusteAsync(AjusteEgresoId, [Linea(pan, 2)])).Debe(HttpStatusCode.Created);
        (await BajaSucursalAsync(Catalogos.SucursalId)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Con_stock_de_envases_no_se_da_de_baja()
    {
        await Api.EjecutarSqlAsync($"""
            INSERT Envase(Codigo, Descripcion, CreateUserId) VALUES ('CAJ', 'Cajón', {Usuario});
            INSERT EnvaseStock(SucursalId, EnvaseId, Stock, CreateUserId) VALUES ({Catalogos.SucursalId}, SCOPE_IDENTITY(), 3, {Usuario});
            """, Ct);

        (await BajaSucursalAsync(Catalogos.SucursalId)).Debe(ReglaDeNegocio, "CAT_SUCURSAL_CON_STOCK");
        (await GuardadaAsync(Catalogos.SucursalId)).ShouldEndWith("|0");
    }

    [Fact]
    public async Task Una_sucursal_inexistente_o_dada_de_baja_devuelve_404()
    {
        await DarDeBajaEnLaBaseAsync(Catalogos.SucursalId);

        foreach (var id in new[] { Inexistente, Catalogos.SucursalId })
        {
            (await Api.GetAsync($"{RutaSucursales}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "CAT_SUCURSAL_NO_ENCONTRADA");
            (await ModificarSucursalAsync(id, "N", "Norte", "0002")).Debe(HttpStatusCode.NotFound, "CAT_SUCURSAL_NO_ENCONTRADA");
            (await BajaSucursalAsync(id)).Debe(HttpStatusCode.NotFound, "CAT_SUCURSAL_NO_ENCONTRADA");
        }
    }
}
