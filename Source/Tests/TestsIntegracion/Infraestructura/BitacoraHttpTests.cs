using System.Net;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Cada pedido a la API queda escrito en la salida del test (método, URL, cuerpo enviado, status y cuerpo recibido),
/// para verlo en el panel de detalles del Explorador de pruebas aunque el test pase.
/// </summary>
public class BitacoraHttpTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task El_pedido_y_la_respuesta_quedan_en_la_salida_del_test()
    {
        (await Api.PostAsync("MIGASOFT/envases", new { userId = Usuario, codigo = "B20", descripcion = "Bidón" }, Ct))
            .Debe(HttpStatusCode.Created);

        var salida = TestContext.Current.TestOutputHelper.ShouldNotBeNull().Output;
        salida.ShouldContain(">>> POST MIGASOFT/envases");
        salida.ShouldContain("\"descripcion\": \"Bidón\"");
        salida.ShouldContain("<<< 201 Created");
        salida.ShouldContain("\"isSuccess\": true");
    }
}
