using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>Lo que garantiza la base sobre la lista predeterminada: una sola vigente por moneda, y siempre activa.</summary>
public class EsquemaListaPrecioTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task Hay_una_sola_lista_predeterminada_vigente_por_moneda()
    {
        await InsertarAsync("GRAL", "ARS", predeterminada: true);
        await InsertarAsync("MAYO", "ARS", predeterminada: false);
        await InsertarAsync("MINO", "ARS", predeterminada: false);
        await InsertarAsync("USD", "USD", predeterminada: true);

        var error = await Should.ThrowAsync<SqlException>(() => InsertarAsync("OTRA", "ARS", predeterminada: true));
        error.Message.ShouldContain("UX_ListaPrecio_Moneda_Predeterminada");

        // Dada de baja la predeterminada, su lugar queda libre.
        await Api.EjecutarSqlAsync("UPDATE ListaPrecio SET IsDeleted = 1 WHERE Codigo = 'GRAL'", Ct);
        await InsertarAsync("OTRA", "ARS", predeterminada: true);
    }

    [Fact]
    public async Task La_predeterminada_no_puede_estar_inactiva()
    {
        var error = await Should.ThrowAsync<SqlException>(() => InsertarAsync("GRAL", "ARS", predeterminada: true, activa: false));
        error.Message.ShouldContain("CK_ListaPrecio_PredeterminadaActiva");

        await InsertarAsync("VIEJA", "ARS", predeterminada: false, activa: false);
    }

    [Fact]
    public async Task Una_lista_nueva_no_es_la_predeterminada_si_no_se_indica()
    {
        await Api.EjecutarSqlAsync(
            $"INSERT ListaPrecio(Codigo, Descripcion, MonedaId, Activo, CreateUserId) SELECT 'X', 'X', Id, 1, {Usuario} FROM Moneda WHERE Codigo = 'ARS'", Ct);

        (await Api.EscalarAsync<bool>("SELECT EsPredeterminada FROM ListaPrecio WHERE Codigo = 'X'", Ct)).ShouldBeFalse();
    }

    private Task InsertarAsync(string codigo, string moneda, bool predeterminada, bool activa = true) =>
        Api.EjecutarSqlAsync(
            $"""
            INSERT ListaPrecio(Codigo, Descripcion, MonedaId, Activo, EsPredeterminada, CreateUserId)
            SELECT '{codigo}', '{codigo}', Id, {(activa ? 1 : 0)}, {(predeterminada ? 1 : 0)}, {Usuario} FROM Moneda WHERE Codigo = '{moneda}'
            """, Ct);
}
