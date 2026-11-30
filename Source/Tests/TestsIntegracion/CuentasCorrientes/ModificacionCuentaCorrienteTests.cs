using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>PUT del ABM: límite, observaciones y activo, protegidos por el RowVersion. Titular y moneda no cambian.</summary>
public class ModificacionCuentaCorrienteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    [Fact]
    public async Task Modificacion_valida_guarda_lo_editable_y_devuelve_una_version_nueva()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId, limiteCredito: 1000m);

        var respuesta = (await ModificarAsync(cuenta.Id, new
        {
            userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 5000m, observaciones = "editada", activo = false
        })).Debe(HttpStatusCode.OK);

        respuesta.Data.GetProperty("limiteCredito").GetDecimal().ShouldBe(5000m);
        respuesta.Data.GetProperty("observaciones").GetString().ShouldBe("editada");
        respuesta.Data.GetProperty("activo").GetBoolean().ShouldBeFalse();
        respuesta.RowVersion.ShouldNotBe(cuenta.RowVersion);
        (await Api.EscalarAsync<int>($"SELECT UpdatedUserId FROM ClienteCuentaCorriente WHERE Id = {cuenta.Id}", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task No_cambia_titular_ni_moneda_aunque_el_body_los_traiga()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var otroCliente = await CrearClienteAsync("B01", "2311111111");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await ModificarAsync(cuenta.Id, new
        {
            userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 1m, clienteId = otroCliente, monedaId = Catalogos.DolaresId
        })).Debe(HttpStatusCode.OK);

        var titular = await Api.EscalarAsync<string>(
            $"SELECT CONCAT(ClienteId, '/', MonedaId) FROM ClienteCuentaCorriente WHERE Id = {cuenta.Id}", Ct);
        titular.ShouldBe($"{clienteId}/{Catalogos.PesosId}");
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409_aunque_los_datos_sean_iguales()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        var cambio = new { userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 5000m, activo = true };
        (await ModificarAsync(cuenta.Id, cambio)).Debe(HttpStatusCode.OK);

        (await ModificarAsync(cuenta.Id, cambio)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }

    [Fact]
    public async Task Sin_version_devuelve_400()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await ModificarAsync(cuenta.Id, new { userId = 2, limiteCredito = 1m })).Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await ModificarAsync(Inexistente, new { userId = 2, rowVersion = cuenta.RowVersion }))
            .Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");
    }
}
