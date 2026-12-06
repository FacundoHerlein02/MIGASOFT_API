using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>
/// Catálogos que alimentan el alta de artículos: tipos de artículo y unidades de medida. Solo traen lo vigente
/// (activo y sin baja).
/// </summary>
public class CatalogosArticuloTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task Tipos_de_articulo_trae_los_sembrados_ordenados_por_descripcion()
    {
        var tipos = (await Api.GetAsync("MIGASOFT/tipos-articulo", Ct)).Debe(HttpStatusCode.OK).Data;

        tipos.EnumerateArray().Select(t => $"{t.GetProperty("id").GetString()}:{t.GetProperty("descripcion").GetString()}")
            .ShouldBe(["I:Insumo", "M:Materia prima", "P:Producto", "S:Servicio"]);
    }

    [Fact]
    public async Task Tipos_de_articulo_no_trae_los_inactivos_ni_los_dados_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT ArticuloTipo(Id, Descripcion, Activo, CreateUserId) VALUES ('X', 'Tipo inactivo', 0, {Usuario});
            INSERT ArticuloTipo(Id, Descripcion, Activo, CreateUserId, IsDeleted, DeletedUserId, DeletedDateUtc)
            VALUES ('Y', 'Tipo borrado', 1, {Usuario}, 1, {Usuario}, SYSUTCDATETIME());
            """,
            "DELETE ArticuloTipo WHERE Id IN ('X', 'Y');",
            async () =>
            {
                var tipos = (await Api.GetAsync("MIGASOFT/tipos-articulo", Ct)).Debe(HttpStatusCode.OK).Data;

                tipos.EnumerateArray().Select(t => t.GetProperty("id").GetString()).ShouldBe(["I", "M", "P", "S"]);
            });

    [Fact]
    public async Task Unidades_de_medida_trae_las_sembradas_ordenadas_por_descripcion_con_su_id()
    {
        var unidades = (await Api.GetAsync("MIGASOFT/unidades-medida", Ct)).Debe(HttpStatusCode.OK).Data;

        unidades.EnumerateArray().Select(u => $"{u.GetProperty("simbolo").GetString()}:{u.GetProperty("descripcion").GetString()}")
            .ShouldBe(["G:Gramo", "KG:Kilogramo", "L:Litro", "ML:Mililitro", "UN:Unidad"]);

        var kilogramoId = await Api.EscalarAsync<int>("SELECT Id FROM UnidadMedida WHERE Simbolo = 'KG'", Ct);
        unidades.EnumerateArray().Single(u => u.GetProperty("simbolo").GetString() == "KG")
            .GetProperty("id").GetInt32().ShouldBe(kilogramoId);
    }

    [Fact]
    public async Task Unidades_de_medida_no_trae_las_inactivas_ni_las_dadas_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT UnidadMedida(Descripcion, Simbolo, Activo, CreateUserId) VALUES ('Tonelada', 'TN', 0, {Usuario});
            INSERT UnidadMedida(Descripcion, Simbolo, Activo, CreateUserId, IsDeleted, DeletedUserId, DeletedDateUtc)
            VALUES ('Centimetro', 'CM', 1, {Usuario}, 1, {Usuario}, SYSUTCDATETIME());
            """,
            "DELETE UnidadMedida WHERE Simbolo IN ('TN', 'CM');",
            async () =>
            {
                var unidades = (await Api.GetAsync("MIGASOFT/unidades-medida", Ct)).Debe(HttpStatusCode.OK).Data;

                unidades.EnumerateArray().Select(u => u.GetProperty("simbolo").GetString())
                    .ShouldBe(["G", "KG", "L", "ML", "UN"]);
            });
}
