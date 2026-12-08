using System.Net;
using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// El bloqueo de seguridad: las escrituras que pueden cambiar quién es administrador se esperan entre sí. Sin él, dos
/// administradores que se desactivan uno al otro a la vez pasan los dos el chequeo y el sistema queda sin ninguno.
/// </summary>
public class ConcurrenciaSeguridadTests(ApiFixture api) : PruebaSeguridad(api)
{
    // El mismo recurso que toma BloqueoSeguridadSql.
    private const string TomarBloqueo = """
        EXEC sp_getapplock @Resource = N'MIGASOFT_SEGURIDAD', @LockMode = N'Exclusive', @LockOwner = N'Transaction';
        """;

    [Fact]
    public async Task Una_modificacion_de_usuario_espera_el_bloqueo_de_seguridad()
    {
        var usuario = await CrearUsuarioAsync("aperez");

        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await EjecutarAsync(conexion, enCurso, TomarBloqueo);

        var modificacion = ModificarUsuarioAsync(usuario, activo: false);
        (await Task.WhenAny(modificacion, Task.Delay(TimeSpan.FromSeconds(2), Ct))).ShouldNotBe(modificacion);

        await enCurso.RollbackAsync(Ct);
        (await modificacion.WaitAsync(TimeSpan.FromSeconds(10), Ct)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Dos_administradores_que_se_desactivan_a_la_vez_dejan_a_uno_activo()
    {
        var idA = (await CrearAdministradorAsync("admina")).GetProperty("id").GetInt32();
        var idB = (await CrearAdministradorAsync("adminb")).GetProperty("id").GetInt32();
        var tokenA = await TokenDeAsync(idA);
        var tokenB = await TokenDeAsync(idB);
        // El administrador de los tests se retira: quedan solo A y B, y cada uno desactiva al otro con su token.
        (await ModificarUsuarioAsync(await UsuarioAsync(await AdministradorTestsIdAsync()), grupoIds: [])).Debe(HttpStatusCode.OK);
        var a = await UsuarioAsync(idA, tokenA);
        var b = await UsuarioAsync(idB, tokenA);

        // Los dos pedidos salen mientras un tercero tiene el bloqueo: arrancan juntos y al soltarlo corren de a uno.
        await using var conexion = new SqlConnection(Api.Cadena);
        await conexion.OpenAsync(Ct);
        await using var enCurso = (SqlTransaction)await conexion.BeginTransactionAsync(Ct);
        await EjecutarAsync(conexion, enCurso, TomarBloqueo);

        var aDesactivaB = ModificarUsuarioAsync(b, activo: false, token: tokenA);
        var bDesactivaA = ModificarUsuarioAsync(a, activo: false, token: tokenB);
        await Task.Delay(TimeSpan.FromMilliseconds(500), Ct);
        await enCurso.RollbackAsync(Ct);

        var respuestas = await Task.WhenAll(aDesactivaB, bDesactivaA).WaitAsync(TimeSpan.FromSeconds(10), Ct);

        respuestas.Select(r => r.Status).Order().ShouldBe([HttpStatusCode.OK, (HttpStatusCode)422]);
        respuestas.Single(r => r.Status != HttpStatusCode.OK).Codigos.ShouldBe(["SEG_ULTIMO_ADMINISTRADOR"]);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Usuario WHERE Id IN ({idA}, {idB}) AND Activo = 1", Ct)).ShouldBe(1);
    }

    private async Task EjecutarAsync(SqlConnection conexion, SqlTransaction transaccion, string sql)
    {
        await using var comando = new SqlCommand(sql, conexion, transaccion);
        await comando.ExecuteNonQueryAsync(Ct);
    }
}
