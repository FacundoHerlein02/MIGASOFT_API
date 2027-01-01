using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>Atajos de los tests de cuenta corriente: rutas del controller y escenarios que se repiten.</summary>
public abstract class PruebaCuentaCorriente(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string Ruta = "MIGASOFT/cuentas-corrientes";

    protected Task<RespuestaApi> AltaAsync(object cuerpo) => Api.PostAsync(Ruta, cuerpo, Ct);

    /// <summary>Alta válida por la API. Devuelve la respuesta, con el Id y el RowVersion de la cuenta.</summary>
    protected async Task<RespuestaApi> CrearCuentaAsync(int clienteId, int monedaId, decimal? limiteCredito = null) =>
        (await AltaAsync(new { clienteId, monedaId, limiteCredito })).Debe(HttpStatusCode.Created);

    protected Task<RespuestaApi> GetAsync(int cuentaId) => Api.GetAsync($"{Ruta}/{cuentaId}", Ct);

    protected Task<RespuestaApi> ModificarAsync(int cuentaId, object cuerpo) => Api.PutAsync($"{Ruta}/{cuentaId}", cuerpo, Ct);

    protected Task<RespuestaApi> BorrarAsync(int cuentaId, string? rowVersion) =>
        Api.DeleteAsync(rowVersion is null
            ? $"{Ruta}/{cuentaId}"
            : $"{Ruta}/{cuentaId}?rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);

    /// <summary>Ids de los clientes que devuelve la búsqueda de titulares sin cuenta en esa moneda.</summary>
    protected async Task<IReadOnlyList<int>> ClientesSinCuentaAsync(int monedaId, string texto)
    {
        var respuesta = (await Api.GetAsync($"{Ruta}/clientes-sin-cuenta?monedaId={monedaId}&q={texto}&limite=50", Ct))
            .Debe(HttpStatusCode.OK);
        return [.. respuesta.Data.EnumerateArray().Select(c => c.GetProperty("id").GetInt32())];
    }

    protected async Task<JsonElement> DetalleClienteAsync(int clienteId) =>
        (await Api.GetAsync($"MIGASOFT/clientes/{clienteId}", Ct)).Debe(HttpStatusCode.OK).Data;

    // PUT del cliente con el estado final: mismos datos y direcciones, y las cuentas que se pasen.
    protected Task<RespuestaApi> ModificarClienteAsync(JsonElement detalle, object[] cuentas, string? razonSocial = null)
    {
        var direcciones = detalle.GetProperty("direcciones").EnumerateArray()
            .Select(d => Direccion(d.GetProperty("id").GetInt32(), d.GetProperty("calle").GetString()!))
            .ToArray();

        return Api.PutAsync($"MIGASOFT/clientes/{detalle.GetProperty("id").GetInt32()}", new
        {
            rowVersion = detalle.GetProperty("rowVersion").GetString(),
            codigo = detalle.GetProperty("codigo").GetString(),
            cuit = detalle.GetProperty("cuit").GetString(),
            razonSocial = razonSocial ?? detalle.GetProperty("razonSocial").GetString(),
            categoriaIVAId = Catalogos.CategoriaIvaId,
            fechaNacimiento = "1990-05-10",
            activo = true,
            direcciones,
            contactos = Array.Empty<object>(),
            cuentasCorrientes = cuentas
        }, Ct);
    }

    /// <summary>PUT del cliente con sus datos de hoy, que solo cambia una cuenta.</summary>
    protected async Task<RespuestaApi> ModificarClienteAsync(int clienteId, object cuenta) =>
        await ModificarClienteAsync(await DetalleClienteAsync(clienteId), [cuenta]);

    protected Task<int> CuentasVivasAsync(int clienteId) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE ClienteId = {clienteId} AND IsDeleted = 0", Ct);
}
