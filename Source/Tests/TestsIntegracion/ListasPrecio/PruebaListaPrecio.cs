using System.Net;
using System.Text.Json;
using TestsIntegracion.Articulos;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.ListasPrecio;

/// <summary>Atajos de los tests de listas de precio: alta y modificación de listas, precios y asignación a clientes.</summary>
public abstract class PruebaListaPrecio(ApiFixture api) : PruebaArticulo(api)
{
    protected const string RutaListas = "MIGASOFT/listas-precio";

    protected Task<RespuestaApi> AltaListaAsync(string codigo, int? monedaId = null, bool predeterminada = false, string? descripcion = null) =>
        Api.PostAsync(RutaListas, new
        {
            codigo,
            descripcion = descripcion ?? $"Lista {codigo}",
            monedaId = monedaId ?? Catalogos.PesosId,
            esPredeterminada = predeterminada
        }, Ct);

    protected async Task<int> CrearListaAsync(string codigo, int? monedaId = null, bool predeterminada = false) =>
        (await AltaListaAsync(codigo, monedaId, predeterminada)).Debe(HttpStatusCode.Created).Id;

    protected async Task<JsonElement> ListaAsync(int id) =>
        (await Api.GetAsync($"{RutaListas}/{id}", Ct)).Debe(HttpStatusCode.OK).Data;

    /// <summary>PUT con el estado final de la lista. Repite lo actual y cambia solo lo que se pase.</summary>
    protected async Task<RespuestaApi> ModificarListaAsync(int id, string? codigo = null, string? descripcion = null,
        bool? activo = null, bool? predeterminada = null, string? rowVersion = null)
    {
        var actual = await ListaAsync(id);
        return await Api.PutAsync($"{RutaListas}/{id}", new
        {
            rowVersion = rowVersion ?? actual.GetProperty("rowVersion").GetString(),
            codigo = codigo ?? actual.GetProperty("codigo").GetString(),
            descripcion = descripcion ?? actual.GetProperty("descripcion").GetString(),
            activo = activo ?? actual.GetProperty("activo").GetBoolean(),
            esPredeterminada = predeterminada ?? actual.GetProperty("esPredeterminada").GetBoolean()
        }, Ct);
    }

    protected async Task<RespuestaApi> BajaListaAsync(int id, string? rowVersion = null)
    {
        rowVersion ??= (await ListaAsync(id)).GetProperty("rowVersion").GetString()!;
        return await Api.DeleteAsync($"{RutaListas}/{id}?rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);
    }

    protected static object Nuevo(int articuloId, decimal precio) => new { articuloId, precio };

    protected Task<RespuestaApi> AltaPreciosAsync(int listaId, params object[] precios) =>
        Api.PostAsync($"{RutaListas}/{listaId}/precios", new { precios }, Ct);

    protected async Task CargarPrecioAsync(int listaId, int articuloId, decimal precio) =>
        (await AltaPreciosAsync(listaId, Nuevo(articuloId, precio))).Debe(HttpStatusCode.Created);

    protected async Task<JsonElement> PreciosAsync(int listaId, string filtro = "") =>
        (await Api.GetAsync($"{RutaListas}/{listaId}/precios{filtro}", Ct)).Debe(HttpStatusCode.OK).Data;

    protected async Task<JsonElement> PrecioDeAsync(int listaId, int articuloId) =>
        (await PreciosAsync(listaId)).GetProperty("items").EnumerateArray()
            .Single(p => p.GetProperty("articuloId").GetInt32() == articuloId);

    protected static object Editado(JsonElement fila, decimal precio) => new
    {
        detalleId = fila.GetProperty("detalleId").GetInt32(),
        precio,
        rowVersion = fila.GetProperty("rowVersion").GetString()
    };

    protected Task<RespuestaApi> ModificarPreciosAsync(int listaId, params object[] precios) =>
        Api.PutAsync($"{RutaListas}/{listaId}/precios", new { precios }, Ct);

    protected Task<RespuestaApi> AsignarAsync(int clienteId, int listaPrecioId) =>
        Api.PostAsync($"MIGASOFT/clientes/{clienteId}/listas-precio", new { listaPrecioId }, Ct);
}
