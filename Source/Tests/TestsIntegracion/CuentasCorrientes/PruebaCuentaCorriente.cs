using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>Atajos de los tests de cuenta corriente: rutas del controller y escenarios que se repiten.</summary>
public abstract class PruebaCuentaCorriente(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string Ruta = "MIGASOFT/cuentas-corrientes";

    protected Task<RespuestaApi> AltaAsync(object cuerpo) => Api.PostAsync(Ruta, cuerpo, Ct);

    /// <summary>Alta válida por la API. Devuelve la respuesta, con el Id y el RowVersion de la cuenta.</summary>
    protected async Task<RespuestaApi> CrearCuentaAsync(int clienteId, int monedaId, decimal? limiteCredito = null) =>
        (await AltaAsync(new { userId = Usuario, clienteId, monedaId, limiteCredito })).Debe(HttpStatusCode.Created);

    protected Task<RespuestaApi> GetAsync(int cuentaId) => Api.GetAsync($"{Ruta}/{cuentaId}", Ct);

    protected Task<RespuestaApi> ModificarAsync(int cuentaId, object cuerpo) => Api.PutAsync($"{Ruta}/{cuentaId}", cuerpo, Ct);

    protected Task<RespuestaApi> BorrarAsync(int cuentaId, string? rowVersion, int? userId = 3)
    {
        var parametros = new List<string>();
        if (userId is not null)
            parametros.Add($"userId={userId}");
        if (rowVersion is not null)
            parametros.Add($"rowVersion={Uri.EscapeDataString(rowVersion)}");

        return Api.DeleteAsync($"{Ruta}/{cuentaId}?{string.Join('&', parametros)}", Ct);
    }

    /// <summary>Ids de los clientes que devuelve la búsqueda de titulares sin cuenta en esa moneda.</summary>
    protected async Task<IReadOnlyList<int>> ClientesSinCuentaAsync(int monedaId, string texto)
    {
        var respuesta = (await Api.GetAsync($"{Ruta}/clientes-sin-cuenta?monedaId={monedaId}&q={texto}&limite=50", Ct))
            .Debe(HttpStatusCode.OK);
        return [.. respuesta.Data.EnumerateArray().Select(c => c.GetProperty("id").GetInt32())];
    }

    protected Task<int> CuentasVivasAsync(int clienteId) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE ClienteId = {clienteId} AND IsDeleted = 0", Ct);
}
