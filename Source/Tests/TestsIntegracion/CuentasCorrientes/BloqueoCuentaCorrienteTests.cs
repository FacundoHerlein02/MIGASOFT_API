using System.Net;
using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>
/// Una venta en curso tiene la cuenta bloqueada. Las bajas la esperan y recién después miran la deuda: si la miraran antes, se
/// daría de baja una cuenta, un autorizado o un cliente que termina debiendo.
/// </summary>
public class BloqueoCuentaCorrienteTests(ApiFixture api) : PruebaAutorizado(api)
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Tope = TimeSpan.FromSeconds(10);

    /// <summary>Lanza el pedido con la cuenta bloqueada, comprueba que espere, hace lo de la venta y la suelta.</summary>
    private async Task<RespuestaApi> DuranteUnaVentaAsync(Func<Task<RespuestaApi>> pedido, Func<Task> venta)
    {
        await TokenOperadorAsync();
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await using (var comando = new SqlCommand($"SELECT Id FROM ClienteCuentaCorriente WITH (UPDLOCK, ROWLOCK) WHERE Id = {CuentaId}", conexion, enCurso))
            await comando.ExecuteScalarAsync(Ct);

        var enEspera = pedido();
        (await Task.WhenAny(enEspera, Task.Delay(Espera, Ct))).ShouldNotBe(enEspera, "tiene que esperar a la venta en curso");
        await venta().WaitAsync(Tope, Ct);
        await enCurso.CommitAsync(Ct);

        return await enEspera.WaitAsync(Tope, Ct);
    }

    private Task VendeAAsync(int clienteId) => AgregarDeudaAsync(CuentaId, clienteId, Catalogos.PesosId);

    [Fact]
    public async Task La_baja_de_la_cuenta_ve_la_deuda_de_la_venta_que_estaba_en_curso()
    {
        var version = await VersionAsync("ClienteCuentaCorriente", CuentaId);

        (await DuranteUnaVentaAsync(() => BorrarAsync(CuentaId, version), () => VendeAAsync(Titular)))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_TIENE_DEUDA");

        (await CuentasVivasAsync(Titular)).ShouldBe(1);
    }

    [Fact]
    public async Task La_baja_del_autorizado_ve_la_deuda_de_la_venta_que_estaba_en_curso()
    {
        var autorizado = await CrearAutorizadoAsync();

        (await DuranteUnaVentaAsync(() => DesvincularAsync(autorizado.Id, autorizado.RowVersion), () => VendeAAsync(ClienteAutorizable)))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_AUTORIZADO_CON_DEUDA");

        (await AutorizadosVivosAsync()).ShouldBe(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task La_baja_del_cliente_ve_la_deuda_de_la_venta_que_estaba_en_curso(bool titular)
    {
        await CrearAutorizadoAsync();
        var cliente = titular ? Titular : ClienteAutorizable;
        var version = Uri.EscapeDataString(await VersionAsync("Cliente", cliente));

        (await DuranteUnaVentaAsync(() => Api.DeleteAsync($"MIGASOFT/clientes/{cliente}?rowVersion={version}", Ct), () => VendeAAsync(cliente)))
            .Debe(HttpStatusCode.UnprocessableEntity, "CLI_DEUDA_CUENTA_CORRIENTE");

        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Cliente WHERE Id = {cliente} AND IsDeleted = 0", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Una_venta_en_curso_no_frena_a_las_demas_cuentas()
    {
        var otra = await CrearCuentaAsync(ClienteAutorizable, Catalogos.PesosId);
        await CrearCuentaAsync(ClienteAutorizable, Catalogos.DolaresId);
        var version = Uri.EscapeDataString(await VersionAsync("Cliente", ClienteAutorizable));
        await TokenOperadorAsync();
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await using (var comando = new SqlCommand($"SELECT Id FROM ClienteCuentaCorriente WITH (UPDLOCK, ROWLOCK) WHERE Id = {CuentaId}", conexion, enCurso))
            await comando.ExecuteScalarAsync(Ct);

        // La baja bloquea su cuenta igual que una venta: si bloqueara de más, esperaría a la otra.
        (await BorrarAsync(otra.Id, otra.RowVersion).WaitAsync(Tope, Ct)).Debe(HttpStatusCode.OK);
        (await CrearAutorizadoAsync(Titular, (await CrearCuentaAsync(ClienteAutorizable, Catalogos.PesosId)).Id).WaitAsync(Tope, Ct)).Debe(HttpStatusCode.Created);
        (await Api.DeleteAsync($"MIGASOFT/clientes/{ClienteAutorizable}?rowVersion={version}", Ct).WaitAsync(Tope, Ct)).Debe(HttpStatusCode.OK);
    }

    /// <summary>Cada baja toma solo lo suyo. Si al recorrer una tabla esperara filas de la otra, se trabarían entre sí.</summary>
    [Fact]
    public async Task Bajas_simultaneas_de_clientes_con_cuentas_y_autorizados_no_se_traban()
    {
        await TokenOperadorAsync();
        for (var ronda = 0; ronda < 6; ronda++)
        {
            var bajas = new List<Func<Task<RespuestaApi>>>();
            for (var i = 0; i < 4; i++)
            {
                var cliente = await CrearClienteAsync($"B{ronda}{i}", $"30{20_000_000 + (ronda * 10 + i) * 1_009}");
                var pesos = (await CrearCuentaAsync(cliente, Catalogos.PesosId)).Id;
                await CrearCuentaAsync(cliente, Catalogos.DolaresId);
                await CrearAutorizadoAsync(ClienteAutorizable, pesos);
                var version = Uri.EscapeDataString(await VersionAsync("Cliente", cliente));
                bajas.Add(() => Api.DeleteAsync($"MIGASOFT/clientes/{cliente}?rowVersion={version}", Ct));
            }

            foreach (var respuesta in await Task.WhenAll(bajas.Select(b => b())))
                respuesta.Debe(HttpStatusCode.OK);
        }

        // Solo queda la cuenta del titular de siempre, y ningún autorizado.
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteCuentaCorriente WHERE IsDeleted = 0", Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM ClienteCuentaCorrienteAutorizado WHERE IsDeleted = 0", Ct)).ShouldBe(0);
    }

    /// <summary>La venta comprueba al cliente (su clave foránea) con la cuenta tomada: si el PUT lo tuviera, se trabarían.</summary>
    [Fact]
    public async Task Modificar_el_cliente_con_sus_cuentas_espera_sin_trabar_a_la_venta_en_curso()
    {
        var cuenta = new { id = CuentaId, rowVersion = await VersionAsync("ClienteCuentaCorriente", CuentaId), limiteCredito = 500m, activo = true };

        (await DuranteUnaVentaAsync(() => ModificarClienteAsync(Titular, cuenta), () => VendeAAsync(Titular))).Debe(HttpStatusCode.OK);

        var estado = (await GetAsync(CuentaId)).Debe(HttpStatusCode.OK).Data;
        (estado.GetProperty("deuda").GetDecimal(), estado.GetProperty("disponible").GetDecimal()).ShouldBe((100m, 400m));
    }
}
