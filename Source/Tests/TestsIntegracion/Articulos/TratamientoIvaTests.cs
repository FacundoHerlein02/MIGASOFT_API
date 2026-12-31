using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>Gravado, exento o no gravado: cómo se carga, cómo se conserva y con qué alícuota va.</summary>
public class TratamientoIvaTests(ApiFixture api) : PruebaArticulo(api)
{
    private Task<int> AlicuotaCeroAsync() => Api.EscalarAsync<int>("SELECT Id FROM AlicuotaIVA WHERE Alicuota = 0", Ct);

    private object AltaCon(string? tratamientoIVA, int alicuotaIVAId) => new
    {
        codigo = "PAN01", descripcion = "Pan", articuloTipoId = "P", unidadMedidaId = KilogramoId, controlaStock = true,
        alicuotaIVAId, tratamientoIVA, codigos = Array.Empty<object>()
    };

    [Fact]
    public async Task Sin_indicarlo_nace_gravado_y_un_exento_sigue_exento_al_editarlo_sin_mandarlo()
    {
        (await CrearAsync("GRA01")).GetProperty("tratamientoIVA").GetString().ShouldBe("G");

        var exento = (await AltaAsync(AltaCon("e", await AlicuotaCeroAsync()))).Debe(HttpStatusCode.Created).Data;
        exento.GetProperty("tratamientoIVA").GetString().ShouldBe("E");

        (await ModificarAsync(exento, [], descripcion: "Otra")).Debe(HttpStatusCode.OK);
        var editado = await DetalleAsync(exento.GetProperty("id").GetInt32());
        (editado.GetProperty("descripcion").GetString(), editado.GetProperty("tratamientoIVA").GetString()).ShouldBe(("Otra", "E"));
    }

    [Fact]
    public async Task Exento_con_IVA_del_21_se_rechaza()
    {
        (await AltaAsync(AltaCon("E", AlicuotaGeneralId))).Debe(HttpStatusCode.UnprocessableEntity, "ART_SIN_IVA_CON_ALICUOTA");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Articulo", Ct)).ShouldBe(0);
    }

    [Theory]
    [InlineData("X")]
    [InlineData("GG")]
    [InlineData("")]
    public async Task Un_valor_desconocido_es_un_error_de_la_solicitud(string tratamiento) =>
        (await AltaAsync(AltaCon(tratamiento, AlicuotaGeneralId))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
}
