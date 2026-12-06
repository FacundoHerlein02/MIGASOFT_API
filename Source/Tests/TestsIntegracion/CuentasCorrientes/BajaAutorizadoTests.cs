using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>DELETE: desvincular (baja lógica) a un autorizado, con RowVersion y sin deuda propia en la cuenta.</summary>
public class BajaAutorizadoTests(ApiFixture api) : PruebaAutorizado(api)
{
    [Fact]
    public async Task Con_deuda_propia_en_la_cuenta_devuelve_422_y_sigue_vinculado()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_AUTORIZADO_CON_DEUDA");

        (await AutorizadosVivosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Cuando_el_titular_paga_lo_que_debia_el_autorizado_se_lo_puede_desvincular()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);
        await PagarDeudaAsync(CuentaId, Titular);

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion)).Debe(HttpStatusCode.OK);

        (await AutorizadosVivosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Un_comprobante_anulado_del_autorizado_no_impide_desvincularlo()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);
        await AnularDeudaAsync(CuentaId);

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion)).Debe(HttpStatusCode.OK);

        (await AutorizadosVivosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task La_deuda_del_titular_no_impide_desvincular_al_autorizado()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, Titular, Catalogos.PesosId);

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Baja_valida_es_logica_con_auditoria_y_desaparece_de_las_consultas()
    {
        var autorizado = await CrearAutorizadoAsync();

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion, userId: 3)).Debe(HttpStatusCode.OK);

        var estado = await Api.EscalarAsync<string>($"""
            SELECT CONCAT(CAST(IsDeleted AS int), '/', DeletedUserId, '/', IIF(DeletedDateUtc IS NULL, 'sin fecha', 'con fecha'))
            FROM ClienteCuentaCorrienteAutorizado WHERE Id = {autorizado.Id}
            """, Ct);
        estado.ShouldBe("1/3/con fecha");
        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO");
        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion)).Debe(HttpStatusCode.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO");
    }

    [Fact]
    public async Task Con_la_version_vieja_devuelve_409_y_sin_version_400()
    {
        var autorizado = await CrearAutorizadoAsync();
        (await ModificarAutorizadoAsync(autorizado.Id, new { userId = 2, rowVersion = autorizado.RowVersion, observaciones = "Cambio" }))
            .Debe(HttpStatusCode.OK);

        (await DesvincularAsync(autorizado.Id, autorizado.RowVersion)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
        (await DesvincularAsync(autorizado.Id, rowVersion: null)).Debe(HttpStatusCode.BadRequest, "GEN_VERSION_REQUERIDA");

        (await AutorizadosVivosAsync()).ShouldBe(1);
    }
}
