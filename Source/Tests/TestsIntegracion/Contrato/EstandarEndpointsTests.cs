using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Contrato;

/// <summary>
/// Estándar REST visto desde afuera: todo alta responde 201 con la URL del recurso nuevo en Location,
/// y un id que no es número no encuentra ruta (404).
/// </summary>
public class EstandarEndpointsTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task El_alta_de_cliente_devuelve_201_con_la_URL_del_cliente_nuevo()
    {
        var alta = (await Api.PostAsync("MIGASOFT/clientes", new
        {
            userId = Usuario,
            codigo = "C01",
            cuit = Cuit.Valido("2310101010"),
            razonSocial = RazonSocial("C01"),
            categoriaIVAId = Catalogos.CategoriaIvaId,
            fechaNacimiento = "1990-05-10",
            direcciones = new[] { Direccion(id: null, calle: "Fiscal") },
            contactos = Array.Empty<object>()
        }, Ct)).Debe(HttpStatusCode.Created);

        alta.RutaCreada.ShouldBe($"MIGASOFT/clientes/{alta.Id}");
        (await Api.GetAsync(alta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Id.ShouldBe(alta.Id);
    }

    [Fact]
    public async Task El_alta_de_cuenta_corriente_devuelve_201_con_la_URL_de_la_cuenta_nueva()
    {
        var clienteId = await CrearClienteAsync("C01", "2310101010");

        var alta = (await Api.PostAsync("MIGASOFT/cuentas-corrientes",
            new { userId = Usuario, clienteId, monedaId = Catalogos.DolaresId }, Ct)).Debe(HttpStatusCode.Created);

        alta.RutaCreada.ShouldBe($"MIGASOFT/cuentas-corrientes/{alta.Id}");
        (await Api.GetAsync(alta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Id.ShouldBe(alta.Id);
    }

    [Fact]
    public async Task El_alta_de_envase_devuelve_201_con_la_URL_del_envase_nuevo()
    {
        var alta = (await Api.PostAsync("MIGASOFT/envases", new { userId = Usuario, codigo = "B20", descripcion = "Bidón" }, Ct))
            .Debe(HttpStatusCode.Created);

        alta.RutaCreada.ShouldBe($"MIGASOFT/envases/{alta.Id}");
        (await Api.GetAsync(alta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Id.ShouldBe(alta.Id);
    }

    [Theory]
    [InlineData("MIGASOFT/clientes/abc")]
    [InlineData("MIGASOFT/cuentas-corrientes/abc")]
    [InlineData("MIGASOFT/envases/abc")]
    [InlineData("MIGASOFT/envases/movimientos/abc")]
    public async Task Un_id_que_no_es_numero_no_encuentra_ruta(string ruta) =>
        (await Api.GetAsync(ruta, Ct)).Status.ShouldBe(HttpStatusCode.NotFound);
}
