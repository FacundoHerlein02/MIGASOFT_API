using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>PUT: observaciones y suspensión (activo = false) de un autorizado, con RowVersion.</summary>
public class ModificacionAutorizadoTests(ApiFixture api) : PruebaAutorizado(api)
{
    [Fact]
    public async Task Se_lo_puede_suspender_aunque_tenga_deuda_y_devuelve_la_version_nueva()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);

        var modificado = (await ModificarAutorizadoAsync(autorizado.Id,
            new { userId = 2, rowVersion = autorizado.RowVersion, observaciones = "No paga", activo = false }))
            .Debe(HttpStatusCode.OK);

        modificado.Data.GetProperty("activo").GetBoolean().ShouldBeFalse();
        modificado.Data.GetProperty("observaciones").GetString().ShouldBe("No paga");
        modificado.RowVersion.ShouldNotBe(autorizado.RowVersion);
        var auditoria = await Api.EscalarAsync<string>($"""
            SELECT CONCAT(CAST(Activo AS int), '/', UpdatedUserId, '/', IIF(UpdatedDateUtc IS NULL, 'sin fecha', 'con fecha'))
            FROM ClienteCuentaCorrienteAutorizado WHERE Id = {autorizado.Id}
            """, Ct);
        auditoria.ShouldBe("0/2/con fecha");
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409_y_no_cambia_nada()
    {
        var autorizado = await CrearAutorizadoAsync();
        (await ModificarAutorizadoAsync(autorizado.Id, new { userId = 2, rowVersion = autorizado.RowVersion, observaciones = "Primero" }))
            .Debe(HttpStatusCode.OK);

        (await ModificarAutorizadoAsync(autorizado.Id, new { userId = 2, rowVersion = autorizado.RowVersion, observaciones = "Segundo" }))
            .Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("observaciones").GetString().ShouldBe("Primero");
    }

    [Fact]
    public async Task Sin_version_devuelve_400_e_inexistente_404()
    {
        var autorizado = await CrearAutorizadoAsync();

        (await ModificarAutorizadoAsync(autorizado.Id, new { userId = 2, activo = false }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await ModificarAutorizadoAsync(Inexistente, new { userId = 2, rowVersion = autorizado.RowVersion }))
            .Debe(HttpStatusCode.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO");

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("activo").GetBoolean().ShouldBeTrue();
    }
}
