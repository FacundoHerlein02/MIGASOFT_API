using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>Todo cambio del límite de crédito queda registrado, venga del ABM de la cuenta o de la ficha del cliente.</summary>
public class HistorialLimiteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    private Task<string> HistorialAsync(int cuentaId) => Api.EscalarAsync<string>($"""
        SELECT ISNULL(STRING_AGG(CONCAT(ISNULL(CONVERT(varchar, LimiteAnterior), 'sin'), '>', ISNULL(CONVERT(varchar, LimiteNuevo), 'sin'),
            ' por ', CreateUserId), ' | ') WITHIN GROUP (ORDER BY Id), '')
        FROM ClienteCuentaCorrienteLimiteCambio WHERE ClienteCuentaCorrienteId = {cuentaId}
        """, Ct);

    private async Task<RespuestaApi> CambiarAsync(int cuentaId, decimal? limite, string? observaciones = null, string? rowVersion = null) =>
        await ModificarAsync(cuentaId, new
        {
            rowVersion = rowVersion ?? await VersionAsync("ClienteCuentaCorriente", cuentaId), limiteCredito = limite, observaciones, activo = true
        });

    [Fact]
    public async Task Cada_cambio_agrega_una_fila_y_lo_demas_no()
    {
        var cuenta = (await CrearCuentaAsync(await CrearClienteAsync("A01", "2310101010"), Catalogos.PesosId, limiteCredito: 1_000m)).Id;
        (await HistorialAsync(cuenta)).ShouldBe("", "el alta no es un cambio");

        (await CambiarAsync(cuenta, 1_000m, "solo la observación")).Debe(HttpStatusCode.OK);
        (await HistorialAsync(cuenta)).ShouldBe("");

        (await CambiarAsync(cuenta, 5_000m)).Debe(HttpStatusCode.OK);
        (await CambiarAsync(cuenta, null)).Debe(HttpStatusCode.OK);
        (await CambiarAsync(cuenta, 0m)).Debe(HttpStatusCode.OK);
        (await HistorialAsync(cuenta)).ShouldBe($"1000.00>5000.00 por {Operador} | 5000.00>sin por {Operador} | sin>0.00 por {Operador}");
    }

    [Fact]
    public async Task Un_cambio_rechazado_por_la_version_no_deja_fila()
    {
        var cuenta = await CrearCuentaAsync(await CrearClienteAsync("A01", "2310101010"), Catalogos.PesosId, limiteCredito: 1_000m);
        (await CambiarAsync(cuenta.Id, 2_000m)).Debe(HttpStatusCode.OK);

        (await CambiarAsync(cuenta.Id, 3_000m, rowVersion: cuenta.RowVersion)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");

        (await HistorialAsync(cuenta.Id)).ShouldBe($"1000.00>2000.00 por {Operador}");
    }

    /// <summary>La base guarda dos decimales: redondearía el resto sin avisar, y el cambio podría terminar siendo ninguno.</summary>
    [Theory]
    [InlineData("1000.001")]
    [InlineData("999.999")]
    [InlineData("99999999999999999")]
    public async Task Un_limite_que_la_base_no_puede_guardar_justo_se_rechaza_en_el_alta_y_en_los_dos_cambios(string valor)
    {
        var limite = decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture);
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        (await AltaAsync(new { clienteId, monedaId = Catalogos.PesosId, limiteCredito = limite }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA").Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe("LimiteCredito");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId, limiteCredito: 1_000m);

        (await CambiarAsync(cuenta.Id, limite)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA").Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe("LimiteCredito");
        (await ModificarClienteAsync(clienteId, new { id = cuenta.Id, rowVersion = cuenta.RowVersion, limiteCredito = limite, activo = true }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA").Cuerpo.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe("CuentasCorrientes[0].LimiteCredito");

        (await HistorialAsync(cuenta.Id)).ShouldBe("");
    }

    [Fact]
    public async Task De_varios_cambios_a_la_vez_entra_uno_solo_y_deja_una_sola_fila()
    {
        var cuenta = await CrearCuentaAsync(await CrearClienteAsync("A01", "2310101010"), Catalogos.PesosId, limiteCredito: 1_000m);

        var respuestas = await Task.WhenAll(Enumerable.Range(1, 6).Select(i => CambiarAsync(cuenta.Id, 1_000m + i, rowVersion: cuenta.RowVersion)));

        respuestas.Count(r => r.Status == HttpStatusCode.OK).ShouldBe(1);
        respuestas.Where(r => r.Status != HttpStatusCode.OK).ShouldAllBe(r => r.Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO") != null);
        var limite = await Api.EscalarAsync<decimal>($"SELECT LimiteCredito FROM ClienteCuentaCorriente WHERE Id = {cuenta.Id}", Ct);
        (await HistorialAsync(cuenta.Id)).ShouldBe(FormattableString.Invariant($"1000.00>{limite:F2} por {Operador}"));
    }

    [Fact]
    public async Task Desde_la_ficha_del_cliente_tambien_queda_registrado()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var cuenta = await CrearCuentaAsync(clienteId, Catalogos.PesosId, limiteCredito: 1_000m);

        (await ModificarClienteAsync(clienteId, new { id = cuenta.Id, rowVersion = cuenta.RowVersion, limiteCredito = 7_777m, activo = true }))
            .Debe(HttpStatusCode.OK);

        (await HistorialAsync(cuenta.Id)).ShouldBe($"1000.00>7777.00 por {Operador}");
    }
}
