using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Facturacion;

/// <summary>
/// Base de los tests de condiciones, marcas y planes. Esas tablas tienen semilla y Respawn no las vacía: antes y después de
/// cada test se borra lo agregado y se vuelve el descuento a 0. Ningún test modifica las marcas ni el plan de la semilla.
/// </summary>
public abstract class PruebaFinanciacion(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string RutaCondiciones = "MIGASOFT/condiciones-venta";
    protected const string RutaMarcas = "MIGASOFT/marcas-tarjeta";
    protected const string RutaPlanes = "MIGASOFT/planes-financiacion";
    protected const HttpStatusCode ReglaDeNegocio = HttpStatusCode.UnprocessableEntity;

    // La semilla: el plan propio de 1 cuota y cinco marcas.
    protected const int PlanBaseId = 1;
    protected const int UltimaMarcaSembrada = 5;

    internal const string Restaurar = """
        DELETE PlanFinanciacion WHERE Id > 1;
        DELETE MarcaTarjeta WHERE Id > 5;
        UPDATE CondicionVenta SET DescuentoPorcentaje = 0, UpdatedUserId = NULL, UpdatedDateUtc = NULL;
        """;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync(Restaurar, Ct);
    }

    public override async ValueTask DisposeAsync()
    {
        // Un comprobante que use un plan de prueba no dejaría borrarlo.
        await Api.LimpiarAsync(CancellationToken.None);
        await Api.EjecutarSqlAsync(Restaurar, CancellationToken.None);
        await base.DisposeAsync();
    }

    protected Task<RespuestaApi> AltaMarcaAsync(string descripcion) => Api.PostAsync(RutaMarcas, new { descripcion }, Ct);

    protected async Task<int> CrearMarcaAsync(string descripcion) =>
        (await AltaMarcaAsync(descripcion)).Debe(HttpStatusCode.Created).Id;

    protected async Task<RespuestaApi> ModificarMarcaAsync(int id, string descripcion, bool activo = true) =>
        await Api.PutAsync($"{RutaMarcas}/{id}", new { rowVersion = await VersionAsync("MarcaTarjeta", id), descripcion, activo }, Ct);

    protected Task<RespuestaApi> AltaPlanAsync(
        string descripcion, int cantidadCuotas = 3, decimal? coeficiente = 1.15m, int? marcaTarjetaId = null) =>
        Api.PostAsync(RutaPlanes, new { descripcion, marcaTarjetaId, cantidadCuotas, coeficiente }, Ct);

    protected async Task<int> CrearPlanAsync(string descripcion, int cantidadCuotas = 3, int? marcaTarjetaId = null) =>
        (await AltaPlanAsync(descripcion, cantidadCuotas, marcaTarjetaId: marcaTarjetaId)).Debe(HttpStatusCode.Created).Id;

    protected async Task<RespuestaApi> ModificarPlanAsync(int id, string descripcion, bool activo = true) =>
        await Api.PutAsync($"{RutaPlanes}/{id}", new { rowVersion = await VersionAsync("PlanFinanciacion", id), descripcion, activo }, Ct);

    protected async Task<RespuestaApi> BajaAsync(string ruta, string tabla, int id) =>
        await Api.DeleteAsync($"{ruta}/{id}?rowVersion={Uri.EscapeDataString(await VersionAsync(tabla, id))}", Ct);

    protected Task<RespuestaApi> BajaMarcaAsync(int id) => BajaAsync(RutaMarcas, "MarcaTarjeta", id);

    protected Task<RespuestaApi> BajaPlanAsync(int id) => BajaAsync(RutaPlanes, "PlanFinanciacion", id);

    protected async Task<string[]> DescripcionesAsync(string ruta) =>
        [.. (await Api.GetAsync(ruta, Ct)).Debe(HttpStatusCode.OK).Data
            .EnumerateArray().Select(e => e.GetProperty("descripcion").GetString()!)];

    protected static string? CampoConError(RespuestaApi respuesta) =>
        respuesta.Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA").Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString();
}
