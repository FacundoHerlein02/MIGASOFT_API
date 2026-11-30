using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>
/// El segundo camino de edición: el PUT del cliente modifica sus cuentas y exige el RowVersion de cada una.
/// Los dos caminos tienen que detectar lo que cambió el otro.
/// </summary>
public class CuentaCorrienteDesdeClienteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    private async Task<JsonElement> DetalleClienteAsync(int clienteId) =>
        (await Api.GetAsync($"MIGASOFT/clientes/{clienteId}", Ct)).Debe(HttpStatusCode.OK).Data;

    // PUT del cliente con el estado final: mismos datos y direcciones, y las cuentas que se pasen.
    private Task<RespuestaApi> ModificarClienteAsync(JsonElement detalle, object[] cuentas, string? razonSocial = null)
    {
        var direcciones = detalle.GetProperty("direcciones").EnumerateArray()
            .Select(d => Direccion(d.GetProperty("id").GetInt32(), d.GetProperty("calle").GetString()!))
            .ToArray();

        return Api.PutAsync($"MIGASOFT/clientes/{detalle.GetProperty("id").GetInt32()}", new
        {
            userId = 2,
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

    [Fact]
    public async Task El_detalle_del_cliente_trae_la_misma_version_de_la_cuenta_que_el_ABM()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        var enCliente = (await DetalleClienteAsync(clienteId)).GetProperty("cuentasCorrientes").EnumerateArray().Single();

        enCliente.GetProperty("rowVersion").GetString().ShouldBe(cuenta.RowVersion);
    }

    [Fact]
    public async Task Con_la_version_vieja_de_la_cuenta_devuelve_409_y_no_cambia_nada_del_cliente()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        (await ModificarAsync(cuenta.Id, new { userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 5000m, activo = true }))
            .Debe(HttpStatusCode.OK);
        var antes = await DetalleClienteAsync(clienteId);

        (await ModificarClienteAsync(antes, [new { id = cuenta.Id, rowVersion = cuenta.RowVersion, limiteCredito = 7m, activo = true }],
            razonSocial: "No debe quedar")).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        // La transacción se deshizo entera: ni la razón social ni la versión del cliente cambiaron.
        var despues = await DetalleClienteAsync(clienteId);
        despues.GetProperty("razonSocial").GetString().ShouldBe(RazonSocial("A01"));
        despues.GetProperty("rowVersion").GetString().ShouldBe(antes.GetProperty("rowVersion").GetString());
    }

    [Fact]
    public async Task Sin_la_version_de_la_cuenta_devuelve_400()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        (await ModificarClienteAsync(await DetalleClienteAsync(clienteId), [new { id = cuenta.Id, limiteCredito = 7m, activo = true }]))
            .Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Con_la_version_correcta_modifica_la_cuenta_y_el_ABM_detecta_el_cambio()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        var respuesta = (await ModificarClienteAsync(await DetalleClienteAsync(clienteId),
            [new { id = cuenta.Id, rowVersion = cuenta.RowVersion, limiteCredito = 7777m, activo = true }])).Debe(HttpStatusCode.OK);

        var modificada = respuesta.Data.GetProperty("cuentasCorrientes").EnumerateArray().Single();
        modificada.GetProperty("limiteCredito").GetDecimal().ShouldBe(7777m);
        modificada.GetProperty("rowVersion").GetString().ShouldNotBe(cuenta.RowVersion);

        // El ABM todavía tiene la versión de antes del PUT del cliente: tiene que chocar.
        (await ModificarAsync(cuenta.Id, new { userId = 2, rowVersion = cuenta.RowVersion, limiteCredito = 1m, activo = true }))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }
}
