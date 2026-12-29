namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Ids de los catálogos mínimos que necesitan los tests. La localidad y la sucursal se cargan en cada test porque la
/// limpieza las borra; el resto viene de las semillas de los scripts.
/// </summary>
public sealed record Catalogos(
    int CategoriaIvaId,
    int LocalidadId,
    int TipoDireccionId,
    int TipoDireccionEntregaId,
    int TipoContactoMailId,
    int TipoContactoTelefonoId,
    int PesosId,
    int DolaresId,
    int SucursalId)
{
    private const string Auditoria = "1";

    public static async Task<Catalogos> SembrarAsync(ApiFixture api, CancellationToken ct)
    {
        var provinciaId = await api.EscalarAsync<int>("SELECT TOP 1 Id FROM Provincia ORDER BY Id", ct);
        var tipoDireccionId = await api.EscalarAsync<int>("SELECT TOP 1 Id FROM TipoDireccion ORDER BY Id", ct);
        var tipoDireccionEntregaId = await api.EscalarAsync<int>(
            $"SELECT TOP 1 Id FROM TipoDireccion WHERE Id <> {tipoDireccionId} ORDER BY Id", ct);
        var mailId = await api.EscalarAsync<int>("SELECT TOP 1 Id FROM TipoContacto WHERE Formato = 'EMAIL' ORDER BY Id", ct);
        var telefonoId = await api.EscalarAsync<int>("SELECT TOP 1 Id FROM TipoContacto WHERE Formato = 'TELEFONO' ORDER BY Id", ct);

        var categoriaIvaId = await api.EscalarAsync<int>("SELECT Id FROM CategoriaIVA WHERE Codigo = 'RI'", ct);
        var pesosId = await api.EscalarAsync<int>("SELECT Id FROM Moneda WHERE Codigo = 'ARS'", ct);
        var dolaresId = await api.EscalarAsync<int>("SELECT Id FROM Moneda WHERE Codigo = 'USD'", ct);

        var localidadId = await InsertarAsync(api,
            $"INSERT Localidad(ProvinciaId, Nombre, CreateUserId) VALUES ({provinciaId}, 'Localidad de prueba', {Auditoria})", ct);
        var sucursalId = await InsertarAsync(api,
            $"INSERT Sucursal(Codigo, Descripcion, Prefijo, CreateUserId) VALUES ('S1', 'Sucursal de prueba', '0001', {Auditoria})", ct);

        return new Catalogos(categoriaIvaId, localidadId, tipoDireccionId, tipoDireccionEntregaId,
            mailId, telefonoId, pesosId, dolaresId, sucursalId);
    }

    private static Task<int> InsertarAsync(ApiFixture api, string insert, CancellationToken ct) =>
        api.EscalarAsync<int>(insert + "; SELECT CAST(SCOPE_IDENTITY() AS int);", ct);
}
