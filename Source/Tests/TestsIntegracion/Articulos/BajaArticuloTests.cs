using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>Baja lógica del artículo y sus códigos: stock, versión y códigos que quedan libres.</summary>
public class BajaArticuloTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task La_baja_da_de_baja_los_codigos_y_los_deja_libres_para_otro_articulo()
    {
        var articulo = await CrearAsync("PAN01", CodigoBarras("7790001"));
        var id = articulo.GetProperty("id").GetInt32();

        (await BorrarAsync(id, articulo.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);

        (await Api.GetAsync($"{Ruta}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "ART_NO_ENCONTRADO");
        (await Api.EscalarAsync<string>(
            $"SELECT CONCAT(CAST(a.IsDeleted AS int), ':', a.DeletedUserId, ':', CAST(c.IsDeleted AS int), ':', c.DeletedUserId) FROM Articulo a JOIN ArticuloCodigo c ON c.ArticuloId = a.Id WHERE a.Id = {id}",
            Ct)).ShouldBe($"1:{Operador}:1:{Operador}");
        (await AltaAsync(Alta("PAN01", [CodigoBarras("7790001")]))).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Con_stock_devuelve_422_y_no_da_de_baja()
    {
        var articulo = await CrearAsync("PAN01");
        var id = articulo.GetProperty("id").GetInt32();
        await CargarStockAsync(id, 0.5m);

        (await BorrarAsync(id, articulo.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.UnprocessableEntity, "ART_CON_STOCK");
        await DetalleAsync(id);
    }

    [Fact]
    public async Task El_stock_de_una_sucursal_dada_de_baja_no_impide_la_baja()
    {
        var articulo = await CrearAsync("PAN01");
        var id = articulo.GetProperty("id").GetInt32();
        var cerrada = await Api.EscalarAsync<int>($"""
            INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId, IsDeleted) VALUES ('S2', 'Cerrada', '0002', {Usuario}, 1);
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """, Ct);
        await CargarStockAsync(id, 3, cerrada);

        (await BorrarAsync(id, articulo.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Con_una_version_vieja_devuelve_409()
    {
        var articulo = await CrearAsync("PAN01");
        (await ModificarAsync(articulo, [], descripcion: "Otra")).Debe(HttpStatusCode.OK);

        (await BorrarAsync(articulo.GetProperty("id").GetInt32(), articulo.GetProperty("rowVersion").GetString()))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }

    [Fact]
    public async Task Un_articulo_inexistente_devuelve_404() =>
        (await BorrarAsync(Inexistente, "AAAAAAAAB9E=")).Debe(HttpStatusCode.NotFound, "ART_NO_ENCONTRADO");

    [Fact]
    public async Task Sin_version_devuelve_400()
    {
        var articulo = await CrearAsync("PAN01");

        (await BorrarAsync(articulo.GetProperty("id").GetInt32(), rowVersion: null)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");
    }
}
