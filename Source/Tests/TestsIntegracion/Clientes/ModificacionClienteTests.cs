using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>
/// PUT del cliente con el estado final: filas con Id se modifican, sin Id se insertan y las ausentes se dan de baja.
/// Protegido por el RowVersion del cliente.
/// </summary>
public class ModificacionClienteTests(ApiFixture api) : PruebaCliente(api)
{
    private async Task<int> ClienteConDosDireccionesYDosContactosAsync(string codigo = "C01", string cuitBase = "2310101010") =>
        (await AltaAsync(Alta(codigo, cuitBase,
            [Direccion(null, "Fiscal"), Direccion(null, "Entrega", esPrincipal: false, Catalogos.TipoDireccionEntregaId)],
            [Mail("viejo@mail.com"), Telefono("011 4555-1234")]))).Debe(HttpStatusCode.Created).Id;

    [Fact]
    public async Task Sincroniza_el_agregado_entero_y_devuelve_una_version_nueva()
    {
        var id = await ClienteConDosDireccionesYDosContactosAsync();
        var antes = await DetalleAsync(id);
        var fiscal = IdDe(antes, "direcciones", "calle", "Fiscal");
        var entrega = IdDe(antes, "direcciones", "calle", "Entrega");
        var mailViejo = IdDe(antes, "contactos", "valor", "viejo@mail.com");
        var telefono = IdDe(antes, "contactos", "valor", "011 4555-1234");

        // La principal pasa de Fiscal a Entrega, se modifica Fiscal, se agrega una dirección y el mail viejo se reemplaza.
        var respuesta = (await ModificarAsync(antes,
            [
                Direccion(fiscal, "Fiscal modificada", esPrincipal: false),
                Direccion(entrega, "Entrega", esPrincipal: true, Catalogos.TipoDireccionEntregaId),
                Direccion(null, "Nueva", esPrincipal: false)
            ],
            [Mail("nuevo@mail.com"), Telefono("011 4555-9999", id: telefono)],
            razonSocial: "Razón social modificada")).Debe(HttpStatusCode.OK);

        var despues = respuesta.Data;
        despues.GetProperty("razonSocial").GetString().ShouldBe("Razón social modificada");
        despues.GetProperty("rowVersion").GetString().ShouldNotBe(antes.GetProperty("rowVersion").GetString());
        despues.GetProperty("direcciones").GetArrayLength().ShouldBe(3);
        IdDe(despues, "direcciones", "calle", "Fiscal modificada").ShouldBe(fiscal);
        despues.GetProperty("direcciones").EnumerateArray().Where(d => d.GetProperty("esPrincipal").GetBoolean())
            .Select(d => d.GetProperty("id").GetInt32()).ShouldBe([entrega]);
        despues.GetProperty("contactos").EnumerateArray().Select(c => c.GetProperty("valor").GetString())
            .ShouldBe(["nuevo@mail.com", "011 4555-9999"], ignoreOrder: true);
        // Baja lógica: la fila sigue en la base, marcada como borrada.
        (await Api.EscalarAsync<bool>($"SELECT IsDeleted FROM ClienteContacto WHERE Id = {mailViejo}", Ct)).ShouldBeTrue();
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409_y_no_cambia_nada()
    {
        var id = await ClienteConDosDireccionesYDosContactosAsync();
        var original = await DetalleAsync(id);
        (await ModificarAsync(original, DireccionesActuales(original), [], razonSocial: "Primer cambio")).Debe(HttpStatusCode.OK);
        var actual = await DetalleAsync(id);

        (await ModificarAsync(original, DireccionesActuales(original), [], razonSocial: "No debe quedar"))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        var final = await DetalleAsync(id);
        final.GetProperty("razonSocial").GetString().ShouldBe("Primer cambio");
        final.GetProperty("rowVersion").GetString().ShouldBe(actual.GetProperty("rowVersion").GetString());
    }

    [Fact]
    public async Task Sin_version_devuelve_400()
    {
        var detalle = await DetalleAsync(await CrearClienteAsync("C01", "2310101010"));

        (await ModificarAsync(detalle, DireccionesActuales(detalle), [], sinVersion: true)).Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Una_direccion_de_otro_cliente_devuelve_fila_invalida()
    {
        var propio = await DetalleAsync(await CrearClienteAsync("C01", "2310101010"));
        var ajeno = await DetalleAsync(await CrearClienteAsync("C02", "2311111111"));
        var direccionAjena = ajeno.GetProperty("direcciones")[0].GetProperty("id").GetInt32();

        (await ModificarAsync(propio, [Direccion(direccionAjena, "Robada")], []))
            .Debe(HttpStatusCode.BadRequest, "CLI_FILA_INVALIDA");
    }

    [Fact]
    public async Task El_CUIT_de_otro_cliente_devuelve_409()
    {
        var propio = await DetalleAsync(await CrearClienteAsync("C01", "2310101010"));
        var ajeno = await DetalleAsync(await CrearClienteAsync("C02", "2311111111"));

        (await ModificarAsync(propio, DireccionesActuales(propio), [], cuit: ajeno.GetProperty("cuit").GetString()))
            .Debe(HttpStatusCode.Conflict, "CLI_CUIT_DUPLICADO");
    }

    [Fact]
    public async Task Dos_direcciones_principales_devuelven_400()
    {
        var detalle = await DetalleAsync(await ClienteConDosDireccionesYDosContactosAsync());
        var direcciones = detalle.GetProperty("direcciones").EnumerateArray()
            .Select(d => Direccion(d.GetProperty("id").GetInt32(), d.GetProperty("calle").GetString()!, esPrincipal: true,
                d.GetProperty("tipoDireccionId").GetInt32()))
            .ToArray();

        (await ModificarAsync(detalle, direcciones, [])).Debe(HttpStatusCode.BadRequest, "CLI_DIRECCION_PRINCIPAL_DUPLICADA");
    }

    [Fact]
    public async Task Cliente_inexistente_devuelve_404()
    {
        var detalle = await DetalleAsync(await CrearClienteAsync("C01", "2310101010"));

        var respuesta = await Api.PutAsync($"{Ruta}/{Inexistente}", new
        {
            userId = 2, rowVersion = detalle.GetProperty("rowVersion").GetString(), codigo = "C99", cuit = Cuit.Valido("2312121212"),
            razonSocial = "X", categoriaIVAId = Catalogos.CategoriaIvaId, fechaNacimiento = "1990-05-10", activo = true,
            direcciones = new[] { Direccion(null, "X") }, contactos = Array.Empty<object>(), cuentasCorrientes = Array.Empty<object>()
        }, Ct);

        respuesta.Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");
    }
}
