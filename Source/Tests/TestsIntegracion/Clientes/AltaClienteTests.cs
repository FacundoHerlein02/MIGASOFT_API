using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>POST MIGASOFT/clientes: cliente con direcciones, contactos y, opcional, su cuenta corriente, todo en una transacción.</summary>
public class AltaClienteTests(ApiFixture api) : PruebaCliente(api)
{
    [Fact]
    public async Task Alta_completa_guarda_cliente_direcciones_contactos_y_cuenta_corriente()
    {
        var respuesta = (await AltaAsync(Alta("C01", "2310101010",
            [Direccion(null, "Fiscal"), Direccion(null, "Entrega", esPrincipal: false, Catalogos.TipoDireccionEntregaId)],
            [Mail("Test@Mail.com"), Telefono("011 4555-1234")],
            new { monedaId = Catalogos.PesosId, limiteCredito = 1000m }))).Debe(HttpStatusCode.Created);

        var detalle = await DetalleAsync(respuesta.Id);
        detalle.GetProperty("rowVersion").GetString().ShouldNotBeNullOrEmpty();
        detalle.GetProperty("direcciones").EnumerateArray().Where(d => d.GetProperty("esPrincipal").GetBoolean())
            .Select(d => d.GetProperty("calle").GetString()).ShouldBe(["Fiscal"]);
        // Cada contacto es el único de su tipo: el dominio lo marca principal solo.
        detalle.GetProperty("contactos").EnumerateArray().ShouldAllBe(c => c.GetProperty("esPrincipal").GetBoolean());
        detalle.GetProperty("cuentasCorrientes").EnumerateArray().Single().GetProperty("limiteCredito").GetDecimal().ShouldBe(1000m);
        (await Api.EscalarAsync<string>($"SELECT ValorNormalizado FROM ClienteContacto WHERE ClienteId = {respuesta.Id} AND TipoContactoId = {Catalogos.TipoContactoMailId}", Ct))
            .ShouldBe("test@mail.com");
    }

    [Fact]
    public async Task Sin_direccion_principal_el_dominio_marca_la_primera()
    {
        var respuesta = (await AltaAsync(Alta("C01", "2310101010",
            [Direccion(null, "Primera", esPrincipal: false), Direccion(null, "Segunda", esPrincipal: false, Catalogos.TipoDireccionEntregaId)],
            []))).Debe(HttpStatusCode.Created);

        (await DetalleAsync(respuesta.Id)).GetProperty("direcciones").EnumerateArray()
            .Where(d => d.GetProperty("esPrincipal").GetBoolean()).Select(d => d.GetProperty("calle").GetString()).ShouldBe(["Primera"]);
    }

    [Fact]
    public async Task CUIT_y_codigo_repetidos_devuelven_409_con_los_dos_errores_juntos()
    {
        await CrearClienteAsync("C01", "2310101010");

        (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "Otra")], [])))
            .Debe(HttpStatusCode.Conflict, "CLI_CUIT_DUPLICADO", "CLI_CODIGO_DUPLICADO");

        (await ClientesGuardadosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Dos_direcciones_principales_devuelven_400()
    {
        (await AltaAsync(Alta("C01", "2310101010",
            [Direccion(null, "A"), Direccion(null, "B", esPrincipal: true, Catalogos.TipoDireccionEntregaId)], [])))
            .Debe(HttpStatusCode.BadRequest, "CLI_DIRECCION_PRINCIPAL_DUPLICADA");

        (await ClientesGuardadosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Categoria_localidad_tipo_de_direccion_y_moneda_inexistentes_devuelven_los_cuatro_errores()
    {
        var direccion = new
        {
            tipoDireccionId = Inexistente, calle = "X", numero = "1", codigoPostal = "1000", localidadId = Inexistente, esPrincipal = true
        };

        var respuesta = (await AltaAsync(Alta("C01", "2310101010", [direccion], [],
            new { monedaId = Inexistente }, categoriaIvaId: Inexistente))).Debe(HttpStatusCode.BadRequest);

        respuesta.Codigos.Count(c => c == "CLI_REFERENCIA_INEXISTENTE").ShouldBe(4, respuesta.ToString());
        (await ClientesGuardadosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CUIT_con_verificador_incorrecto_lo_rechaza_FluentValidation() =>
        (await AltaAsync(Alta("C01", "", [Direccion(null, "A")], [], cuit: "20-12345678-5")))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

    [Fact]
    public async Task Mail_con_formato_invalido_devuelve_400() =>
        (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [Mail("no-es-un-mail")])))
            .Debe(HttpStatusCode.BadRequest, "CLI_CONTACTO_INVALIDO");

    [Fact]
    public async Task Sin_usuario_devuelve_400_y_no_guarda_nada()
    {
        (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [], userId: 0))).Status.ShouldBe(HttpStatusCode.BadRequest);

        (await ClientesGuardadosAsync()).ShouldBe(0);
    }
}
