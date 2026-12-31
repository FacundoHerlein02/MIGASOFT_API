using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CatalogosGenerales;

/// <summary>
/// Un alta que choca con otra todavía sin confirmar: la validación previa no la ve, así que la frena el índice único. La
/// respuesta tiene que ser el mismo 409 que da la validación, no un 500.
/// </summary>
public class ConcurrenciaCatalogosTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Theory]
    [InlineData("N", "Norte", "0009", "CAT_SUCURSAL_CODIGO_EN_USO")]
    [InlineData("X", "Sur", "0009", "CAT_SUCURSAL_DESCRIPCION_EN_USO")]
    [InlineData("X", "Norte", "0002", "CAT_SUCURSAL_PREFIJO_EN_USO")]
    public async Task Una_sucursal_que_choca_con_un_alta_en_curso_recibe_409(string codigo, string descripcion, string prefijo, string error)
    {
        await ChocarConUnAltaEnCursoAsync(
            $"INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId) VALUES ('N', 'Sur', '0002', {Usuario})",
            "MIGASOFT/sucursales", new { codigo, descripcion, prefijo }, error);

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Sucursal", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task Una_localidad_que_choca_con_un_alta_en_curso_recibe_409()
    {
        var provinciaId = await Api.EscalarAsync<int>("SELECT Id FROM Provincia WHERE Codigo = '03'", Ct);

        await ChocarConUnAltaEnCursoAsync(
            $"INSERT Localidad(ProvinciaId, Nombre, CreateUserId) VALUES ({provinciaId}, 'Villa Maria', {Usuario})",
            "MIGASOFT/localidades", new { provinciaId, nombre = "Villa María" }, "CAT_LOCALIDAD_DUPLICADA");

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Localidad WHERE ProvinciaId = {provinciaId}", Ct)).ShouldBe(1);
    }
}
