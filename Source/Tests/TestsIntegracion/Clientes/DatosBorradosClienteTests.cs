using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>Un dato dado de baja (IsDeleted = 1) es como si no existiera: no se puede usar en un cliente.</summary>
public class DatosBorradosClienteTests(ApiFixture api) : PruebaCliente(api)
{
    private Task BorrarEnLaBaseAsync(string tabla, int id) =>
        Api.EjecutarSqlAsync($"UPDATE {tabla} SET IsDeleted = 1 WHERE Id = {id}", Ct);

    [Fact]
    public async Task Alta_con_categoria_localidad_tipo_de_direccion_y_moneda_borradas_devuelve_los_cuatro_errores()
    {
        await BorrarEnLaBaseAsync("CategoriaIVA", Catalogos.CategoriaIvaId);
        await BorrarEnLaBaseAsync("Localidad", Catalogos.LocalidadId);
        await BorrarEnLaBaseAsync("Moneda", Catalogos.PesosId);
        // TipoDireccion viene con semilla y Respawn no la limpia: hay que devolverla a su estado pase lo que pase.
        await BorrarEnLaBaseAsync("TipoDireccion", Catalogos.TipoDireccionId);
        try
        {
            var respuesta = (await AltaAsync(Alta("C01", "2310101010", [Direccion(null, "A")], [],
                new { monedaId = Catalogos.PesosId }))).Debe(HttpStatusCode.BadRequest);

            respuesta.Codigos.Count(c => c == "CLI_REFERENCIA_INEXISTENTE").ShouldBe(4, respuesta.ToString());
            (await ClientesGuardadosAsync()).ShouldBe(0);
        }
        finally
        {
            await Api.EjecutarSqlAsync($"UPDATE TipoDireccion SET IsDeleted = 0 WHERE Id = {Catalogos.TipoDireccionId}", Ct);
        }
    }

    [Fact]
    public async Task Modificacion_que_mantiene_una_localidad_borrada_obliga_a_cambiarla()
    {
        var id = await CrearClienteAsync("C01", "2310101010");
        await BorrarEnLaBaseAsync("Localidad", Catalogos.LocalidadId);
        var detalle = await DetalleAsync(id);

        (await ModificarAsync(detalle, DireccionesActuales(detalle), []))
            .Debe(HttpStatusCode.BadRequest, "CLI_REFERENCIA_INEXISTENTE");
    }
}
