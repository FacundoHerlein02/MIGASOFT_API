using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>
/// Atajos de los tests de autorizados: cada test arranca con un titular (T01) con cuenta en pesos y un cliente
/// (A01) listo para autorizar.
/// </summary>
public abstract class PruebaAutorizado(ApiFixture api) : PruebaCuentaCorriente(api)
{
    protected int Titular { get; private set; }

    protected int ClienteAutorizable { get; private set; }

    protected int CuentaId { get; private set; }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Titular = await CrearClienteAsync("T01", "2310101010");
        ClienteAutorizable = await CrearClienteAsync("A01", "2311111111");
        CuentaId = (await CrearCuentaAsync(Titular, Catalogos.PesosId)).Id;
    }

    protected static string RutaAutorizados(int cuentaId) => $"{Ruta}/{cuentaId}/autorizados";

    protected Task<RespuestaApi> AutorizarAsync(int cuentaId, object cuerpo) =>
        Api.PostAsync(RutaAutorizados(cuentaId), cuerpo, Ct);

    /// <summary>Alta válida por la API. Devuelve la respuesta, con el Id y el RowVersion del autorizado.</summary>
    protected async Task<RespuestaApi> CrearAutorizadoAsync(int? clienteId = null, int? cuentaId = null) =>
        (await AutorizarAsync(cuentaId ?? CuentaId, new { userId = Usuario, clienteId = clienteId ?? ClienteAutorizable }))
            .Debe(HttpStatusCode.Created);

    protected Task<RespuestaApi> GetAutorizadoAsync(int id, int? cuentaId = null) =>
        Api.GetAsync($"{RutaAutorizados(cuentaId ?? CuentaId)}/{id}", Ct);

    protected Task<RespuestaApi> ListarAsync(int? cuentaId = null) => Api.GetAsync(RutaAutorizados(cuentaId ?? CuentaId), Ct);

    protected Task<RespuestaApi> ModificarAutorizadoAsync(int id, object cuerpo) =>
        Api.PutAsync($"{RutaAutorizados(CuentaId)}/{id}", cuerpo, Ct);

    protected Task<RespuestaApi> DesvincularAsync(int id, string? rowVersion, int userId = 3)
    {
        var version = rowVersion is null ? string.Empty : $"&rowVersion={Uri.EscapeDataString(rowVersion)}";
        return Api.DeleteAsync($"{RutaAutorizados(CuentaId)}/{id}?userId={userId}{version}", Ct);
    }

    protected Task<int> AutorizadosVivosAsync() => Api.EscalarAsync<int>(
        $"SELECT COUNT(*) FROM ClienteCuentaCorrienteAutorizado WHERE ClienteCuentaCorrienteId = {CuentaId} AND IsDeleted = 0", Ct);
}
