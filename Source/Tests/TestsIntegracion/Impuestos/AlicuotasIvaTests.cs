using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Impuestos;

/// <summary>Alícuotas de IVA vigentes que se pueden asignar a un artículo.</summary>
public class AlicuotasIvaTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task Trae_las_alicuotas_sembradas_ordenadas_por_porcentaje_con_su_id()
    {
        var alicuotas = (await Api.GetAsync("MIGASOFT/alicuotas-iva", Ct)).Debe(HttpStatusCode.OK).Data;

        alicuotas.EnumerateArray().Select(a => a.GetProperty("descripcion").GetString())
            .ShouldBe(["IVA 0%", "IVA 10,5%", "IVA 21%", "IVA 27%"]);
        alicuotas.EnumerateArray().Select(a => a.GetProperty("alicuota").GetDecimal()).ShouldBe([0m, 10.5m, 21m, 27m]);

        var generalId = await Api.EscalarAsync<int>("SELECT Id FROM AlicuotaIVA WHERE CodigoArca = 5", Ct);
        alicuotas.EnumerateArray().Single(a => a.GetProperty("alicuota").GetDecimal() == 21m)
            .GetProperty("id").GetInt32().ShouldBe(generalId);
    }

    [Fact]
    public async Task No_trae_las_alicuotas_dadas_de_baja() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT AlicuotaIVA(CodigoArca, Descripcion, Alicuota, CreateUserId, IsDeleted, DeletedUserId, DeletedDateUtc)
            VALUES (8, 'IVA dado de baja', 5, {Usuario}, 1, {Usuario}, SYSUTCDATETIME());
            """,
            "DELETE AlicuotaIVA WHERE Descripcion = 'IVA dado de baja';",
            async () =>
            {
                var alicuotas = (await Api.GetAsync("MIGASOFT/alicuotas-iva", Ct)).Debe(HttpStatusCode.OK).Data;

                alicuotas.EnumerateArray().Select(a => a.GetProperty("alicuota").GetDecimal()).ShouldBe([0m, 10.5m, 21m, 27m]);
            });
}
