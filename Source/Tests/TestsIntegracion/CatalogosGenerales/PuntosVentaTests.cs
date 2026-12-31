using System.Net;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CatalogosGenerales;

/// <summary>
/// ABM de puntos de venta y su asignación a las sucursales: el número es único para siempre y fijo desde que numeró un
/// comprobante, y no se da de baja uno que usa una sucursal.
/// </summary>
public class PuntosVentaTests(ApiFixture api) : PruebaArticulo(api)
{
    private const string RutaPuntos = "MIGASOFT/puntos-venta";
    private const string RutaSucursales = "MIGASOFT/sucursales";
    private const HttpStatusCode ReglaDeNegocio = HttpStatusCode.UnprocessableEntity;

    private Task<RespuestaApi> AltaPuntoAsync(int numero, string descripcion = "Mostrador") =>
        Api.PostAsync(RutaPuntos, new { numero, descripcion }, Ct);

    private async Task<int> CrearPuntoAsync(int numero) => (await AltaPuntoAsync(numero)).Debe(HttpStatusCode.Created).Id;

    private async Task<RespuestaApi> ModificarPuntoAsync(int id, int numero, string descripcion = "Mostrador", bool activo = true) =>
        await Api.PutAsync($"{RutaPuntos}/{id}",
            new { rowVersion = await VersionAsync("PuntoVenta", id), numero, descripcion, activo }, Ct);

    private async Task<RespuestaApi> BajaPuntoAsync(int id) =>
        await Api.DeleteAsync($"{RutaPuntos}/{id}?rowVersion={Uri.EscapeDataString(await VersionAsync("PuntoVenta", id))}", Ct);

    private async Task<RespuestaApi> AsignarAsync(int sucursalId, int? puntoVentaId, string descripcion = "Sucursal de prueba") =>
        await Api.PutAsync($"{RutaSucursales}/{sucursalId}",
            new { rowVersion = await VersionAsync("Sucursal", sucursalId), codigo = "S1", descripcion, prefijo = "0001", puntoVentaId }, Ct);

    private Task<string> GuardadoAsync(int id) => Api.EscalarAsync<string>(
        $"SELECT CONCAT(Numero, '|', Descripcion, '|', CAST(Activo AS int), '|', CAST(IsDeleted AS int)) FROM PuntoVenta WHERE Id = {id}", Ct);

    private Task<int> PuntoDeAsync(int sucursalId) =>
        Api.EscalarAsync<int>($"SELECT ISNULL(PuntoVentaId, 0) FROM Sucursal WHERE Id = {sucursalId}", Ct);

    /// <summary>El contador de facturas B del punto de venta, como lo deja una emisión (o quien lo carga a mano).</summary>
    private Task NumerarAsync(int numero) => Api.EjecutarSqlAsync($"""
        INSERT SecuenciaNumerica(ObjetoId, TipoComprobanteId, PuntoVenta, UltimoNumero, CreateUserId)
        SELECT o.Id, t.Id, {numero}, 1, {Usuario} FROM SecuenciaObjeto o CROSS JOIN TipoComprobante t
        WHERE o.Codigo = 'COMPROBANTE' AND t.Codigo = 'FACTB';
        """, Ct);

    [Fact]
    public async Task Alta_guarda_activo_sin_espacios_sobrantes_con_su_autor_y_se_puede_leer()
    {
        var respuesta = (await AltaPuntoAsync(3, " Casa central ")).Debe(HttpStatusCode.Created);

        var punto = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        punto.GetProperty("id").GetInt32().ShouldBe(respuesta.Id);
        punto.GetProperty("numero").GetInt32().ShouldBe(3);
        punto.GetProperty("descripcion").GetString().ShouldBe("Casa central");
        punto.GetProperty("activo").GetBoolean().ShouldBeTrue();
        punto.GetProperty("rowVersion").GetString().ShouldBe(await VersionAsync("PuntoVenta", respuesta.Id));
        (await GuardadoAsync(respuesta.Id)).ShouldBe("3|Casa central|1|0");
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM PuntoVenta WHERE Id = {respuesta.Id}", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task La_lista_va_por_numero_y_trae_los_inactivos_solo_a_pedido()
    {
        await CrearPuntoAsync(9);
        await CrearPuntoAsync(2);
        (await ModificarPuntoAsync(await CrearPuntoAsync(5), 5, activo: false)).Debe(HttpStatusCode.OK);
        (await BajaPuntoAsync(await CrearPuntoAsync(7))).Debe(HttpStatusCode.OK);

        (await NumerosAsync("")).ShouldBe([2, 9]);
        (await NumerosAsync("?incluirInactivos=true")).ShouldBe([2, 5, 9]);
    }

    private async Task<int[]> NumerosAsync(string filtro) =>
        [.. (await Api.GetAsync(RutaPuntos + filtro, Ct)).Debe(HttpStatusCode.OK).Data
            .EnumerateArray().Select(p => p.GetProperty("numero").GetInt32())];

    [Theory]
    [InlineData(0, "Mostrador", "Numero")]
    [InlineData(10000, "Mostrador", "Numero")]
    [InlineData(70000, "Mostrador", "Numero")]
    [InlineData(1, "  ", "Descripcion")]
    [InlineData(1, "LARGA", "Descripcion")]
    public async Task Datos_mal_formados_devuelven_400_con_el_campo_y_no_guardan(int numero, string descripcion, string campo)
    {
        var id = await CrearPuntoAsync(8);
        var texto = descripcion == "LARGA" ? new string('x', 81) : descripcion;

        foreach (var respuesta in new[] { await AltaPuntoAsync(numero, texto), await ModificarPuntoAsync(id, numero, texto) })
        {
            respuesta.Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
            respuesta.Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe(campo);
        }
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM PuntoVenta", Ct)).ShouldBe(1);
        (await GuardadoAsync(id)).ShouldBe("8|Mostrador|1|0");
    }

    [Fact]
    public async Task El_numero_no_se_repite_nunca_ni_con_uno_dado_de_baja()
    {
        await CrearPuntoAsync(1);
        (await BajaPuntoAsync(await CrearPuntoAsync(2))).Debe(HttpStatusCode.OK);
        var id = await CrearPuntoAsync(3);

        foreach (var usado in new[] { 1, 2 })
        {
            (await AltaPuntoAsync(usado)).Debe(HttpStatusCode.Conflict, "CAT_PUNTO_VENTA_NUMERO_EN_USO");
            (await ModificarPuntoAsync(id, usado)).Debe(HttpStatusCode.Conflict, "CAT_PUNTO_VENTA_NUMERO_EN_USO");
        }
        (await GuardadoAsync(id)).ShouldBe("3|Mostrador|1|0");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM PuntoVenta", Ct)).ShouldBe(3);
    }

    [Fact]
    public async Task El_numero_se_corrige_hasta_que_numera_y_despues_solo_cambia_el_resto()
    {
        var id = await CrearPuntoAsync(3);

        (await ModificarPuntoAsync(id, 4, "Local")).Debe(HttpStatusCode.OK).Data.GetProperty("numero").GetInt32().ShouldBe(4);
        (await GuardadoAsync(id)).ShouldBe("4|Local|1|0");

        await NumerarAsync(4);
        (await ModificarPuntoAsync(id, 5, "Otro")).Debe(ReglaDeNegocio, "CAT_PUNTO_VENTA_NUMERO_USADO");
        (await GuardadoAsync(id)).ShouldBe("4|Local|1|0");

        (await ModificarPuntoAsync(id, 4, "Otro", activo: false)).Debe(HttpStatusCode.OK);
        (await GuardadoAsync(id)).ShouldBe("4|Otro|0|0");
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM PuntoVenta WHERE Id = {id} AND UpdatedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Varias_sucursales_comparten_un_punto_de_venta_y_se_les_puede_sacar()
    {
        var punto = await CrearPuntoAsync(1);
        var respuesta = (await Api.PostAsync(RutaSucursales,
            new { codigo = "S2", descripcion = "Norte", prefijo = "0002", puntoVentaId = punto }, Ct)).Debe(HttpStatusCode.Created);

        var data = (await AsignarAsync(Catalogos.SucursalId, punto)).Debe(HttpStatusCode.OK).Data;

        data.GetProperty("puntoVentaId").GetInt32().ShouldBe(punto);
        (await PuntoDeAsync(respuesta.Id)).ShouldBe(punto);
        (await PuntoDeAsync(Catalogos.SucursalId)).ShouldBe(punto);
        (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data.GetProperty("puntoVentaId").GetInt32().ShouldBe(punto);

        (await AsignarAsync(Catalogos.SucursalId, null)).Debe(HttpStatusCode.OK);
        (await PuntoDeAsync(Catalogos.SucursalId)).ShouldBe(0);
        (await PuntoDeAsync(respuesta.Id)).ShouldBe(punto);
    }

    [Fact]
    public async Task No_se_asigna_uno_inexistente_inactivo_o_dado_de_baja()
    {
        var inactivo = await CrearPuntoAsync(1);
        (await ModificarPuntoAsync(inactivo, 1, activo: false)).Debe(HttpStatusCode.OK);
        var deBaja = await CrearPuntoAsync(2);
        (await BajaPuntoAsync(deBaja)).Debe(HttpStatusCode.OK);

        foreach (var puntoVentaId in new[] { Inexistente, inactivo, deBaja })
        {
            (await AsignarAsync(Catalogos.SucursalId, puntoVentaId)).Debe(HttpStatusCode.BadRequest, "CAT_REFERENCIA_INEXISTENTE");
            (await Api.PostAsync(RutaSucursales, new { codigo = "S2", descripcion = "Norte", prefijo = "0002", puntoVentaId }, Ct))
                .Debe(HttpStatusCode.BadRequest, "CAT_REFERENCIA_INEXISTENTE");
        }
        (await PuntoDeAsync(Catalogos.SucursalId)).ShouldBe(0);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Sucursal", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Una_sucursal_con_su_punto_de_venta_inactivo_se_puede_seguir_editando()
    {
        var punto = await CrearPuntoAsync(1);
        (await AsignarAsync(Catalogos.SucursalId, punto)).Debe(HttpStatusCode.OK);
        (await ModificarPuntoAsync(punto, 1, activo: false)).Debe(HttpStatusCode.OK);

        (await AsignarAsync(Catalogos.SucursalId, punto, descripcion: "Central")).Debe(HttpStatusCode.OK);

        (await Api.EscalarAsync<string>($"SELECT Descripcion FROM Sucursal WHERE Id = {Catalogos.SucursalId}", Ct)).ShouldBe("Central");
    }

    [Fact]
    public async Task No_se_da_de_baja_si_lo_usa_una_sucursal_vigente_y_al_soltarlo_si()
    {
        var punto = await CrearPuntoAsync(1);
        (await AsignarAsync(Catalogos.SucursalId, punto)).Debe(HttpStatusCode.OK);

        (await BajaPuntoAsync(punto)).Debe(ReglaDeNegocio, "CAT_PUNTO_VENTA_EN_USO");
        (await GuardadoAsync(punto)).ShouldBe("1|Mostrador|1|0");

        await Api.EjecutarSqlAsync($"UPDATE Sucursal SET IsDeleted = 1 WHERE Id = {Catalogos.SucursalId}", Ct);
        (await BajaPuntoAsync(punto)).Debe(HttpStatusCode.OK);
        (await Api.EscalarAsync<int>(
            $"SELECT DeletedUserId FROM PuntoVenta WHERE Id = {punto} AND IsDeleted = 1 AND DeletedDateUtc IS NOT NULL", Ct)).ShouldBe(Operador);
    }

    [Fact]
    public async Task Con_una_version_vieja_o_sin_ella_no_se_modifica_ni_se_da_de_baja()
    {
        var id = await CrearPuntoAsync(1);
        var vieja = await VersionAsync("PuntoVenta", id);
        (await ModificarPuntoAsync(id, 1, "Nueva")).Debe(HttpStatusCode.OK);

        (await Api.PutAsync($"{RutaPuntos}/{id}", new { rowVersion = vieja, numero = 1, descripcion = "Vieja", activo = true }, Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.DeleteAsync($"{RutaPuntos}/{id}?rowVersion={Uri.EscapeDataString(vieja)}", Ct))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await Api.PutAsync($"{RutaPuntos}/{id}", new { numero = 1, descripcion = "Sin", activo = true }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await Api.PutAsync($"{RutaPuntos}/{id}", new { rowVersion = await VersionAsync("PuntoVenta", id), numero = 1, descripcion = "Sin" }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await Api.DeleteAsync($"{RutaPuntos}/{id}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await GuardadoAsync(id)).ShouldBe("1|Nueva|1|0");
    }

    [Fact]
    public async Task Uno_inexistente_o_dado_de_baja_devuelve_404()
    {
        var deBaja = await CrearPuntoAsync(1);
        (await BajaPuntoAsync(deBaja)).Debe(HttpStatusCode.OK);

        foreach (var id in new[] { Inexistente, deBaja })
        {
            (await Api.GetAsync($"{RutaPuntos}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "CAT_PUNTO_VENTA_NO_ENCONTRADO");
            (await ModificarPuntoAsync(id, 2)).Debe(HttpStatusCode.NotFound, "CAT_PUNTO_VENTA_NO_ENCONTRADO");
            (await BajaPuntoAsync(id)).Debe(HttpStatusCode.NotFound, "CAT_PUNTO_VENTA_NO_ENCONTRADO");
        }
    }
}
