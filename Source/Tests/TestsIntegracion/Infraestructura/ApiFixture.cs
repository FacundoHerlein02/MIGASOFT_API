using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Respawn;
using Respawn.Graph;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// Se crea una vez por corrida: arma la base de tests si los scripts cambiaron, levanta la API en memoria
/// y prepara Respawn para vaciar los datos antes de cada test.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private ApiFactory _factory = null!;
    private HttpClient _cliente = null!;
    private Respawner _limpiador = null!;

    public string Cadena { get; } = ConexionTests.Resolver();

    /// <summary>Los servicios de la API en memoria: para correr los comandos de consola contra la base de tests.</summary>
    public IServiceProvider Servicios => _factory.Services;

    /// <summary>El hasher de la API: un test lo usa para detener un request en la verificación de la clave.</summary>
    internal HasherConPausa Hasher => (HasherConPausa)_factory.Services.GetRequiredService<IHasherClaves>();

    public async ValueTask InitializeAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await EsquemaTests.PrepararAsync(Cadena, ct);
        await CrearUsuariosDePruebaAsync(ct);

        _factory = new ApiFactory(Cadena);
        _cliente = _factory.CreateClient();
        VerificarQueLaApiUsaLaBaseDeTests();

        await using var conexion = await AbrirAsync(ct);
        _limpiador = await Respawner.CreateAsync(conexion, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer,
            TablesToIgnore = [.. EsquemaTests.TablasConSemilla().Select(t => new Table("dbo", t))]
        });
    }

    public async ValueTask DisposeAsync()
    {
        _cliente.Dispose();
        await _factory.DisposeAsync();
    }

    // La auditoría tiene FK a Usuario: los tests usan el 1 (SISTEMA, de la semilla) y además el 2 y el 3 para los
    // casos con otro usuario. El 2 es además el operador con token (ver PruebaIntegracion.Operador). Usuario tiene semilla, así que la limpieza no los borra y alcanza con crearlos una vez.
    private Task CrearUsuariosDePruebaAsync(CancellationToken ct) => EjecutarSqlAsync("""
        SET IDENTITY_INSERT Usuario ON;
        INSERT INTO Usuario (Id, NombreUsuario, Nombre, Apellido, CreateUserId)
        SELECT v.Id, v.NombreUsuario, 'Usuario', v.Apellido, 1
        FROM (VALUES (2, 'PRUEBA2', 'de prueba 2'), (3, 'PRUEBA3', 'de prueba 3')) AS v (Id, NombreUsuario, Apellido)
        WHERE NOT EXISTS (SELECT 1 FROM Usuario u WHERE u.Id = v.Id);
        SET IDENTITY_INSERT Usuario OFF;
        -- El 2 opera en los tests con un token emitido a mano: con la clave temporal pendiente la API lo frenaría.
        UPDATE Usuario SET DebeCambiarClave = 0 WHERE Id = 2 AND DebeCambiarClave = 1;
        """, ct);

    /// <summary>Borra los datos de todas las tablas, menos los catálogos que cargan los scripts.</summary>
    public async Task LimpiarAsync(CancellationToken ct)
    {
        await using var conexion = await AbrirAsync(ct);
        await _limpiador.ResetAsync(conexion);
    }

    /// <summary>Se pasa como token para mandar un pedido sin "Authorization" (anónimo).</summary>
    public const string SinToken = "";

    /// <summary>
    /// El token que llevan los pedidos que no pasan uno. Lo define la base de cada test antes de empezar
    /// (ver PruebaIntegracion y PruebaSeguridad); se pide recién en el primer pedido que lo necesita.
    /// </summary>
    public Func<Task<string>>? TokenPorDefecto { get; set; }

    /// <summary>
    /// Abre una sesión para el usuario y firma su token de acceso con la clave de la API, sin pasar por el login
    /// (que hashea la clave a propósito lento). La sesión vale lo mismo que una del login: la API la valida contra la base.
    /// </summary>
    public async Task<string> EmitirTokenAsync(int usuarioId, CancellationToken ct)
    {
        var sesionId = Guid.NewGuid();
        await EjecutarSqlAsync($"""
            INSERT UsuarioSesion(UsuarioId, RefreshTokenHash, FamiliaId, ExpiraDateUtc)
            VALUES ({usuarioId}, CRYPT_GEN_RANDOM(32), '{sesionId}', DATEADD(HOUR, 12, SYSUTCDATETIME()));
            """, ct);
        var stamp = await EscalarAsync<Guid>($"SELECT SecurityStamp FROM Usuario WHERE Id = {usuarioId}", ct);

        var emisor = _factory.Services.GetRequiredService<IEmisorTokens>();
        // Del token solo importan usuario, sesión y stamp: lo demás lo vuelve a leer la API en cada pedido.
        var sesion = new SesionVigente(sesionId, usuarioId, string.Empty, string.Empty, string.Empty, stamp,
            DebeCambiarClave: false, ExpiraUtc: DateTime.UtcNow.AddHours(12), Permisos: []);
        return emisor.Emitir(sesion).Token;
    }

    /// <summary>
    /// Sin <paramref name="token"/>, el pedido lleva el de <see cref="TokenPorDefecto"/>; con
    /// <see cref="SinToken"/>, ninguno; con otro, "Authorization: Bearer token".
    /// </summary>
    public Task<RespuestaApi> GetAsync(string url, CancellationToken ct, string? token = null) =>
        EnviarAsync(HttpMethod.Get, url, null, ct, token);

    public Task<RespuestaApi> PostAsync(string url, object? cuerpo, CancellationToken ct, string? token = null) =>
        EnviarAsync(HttpMethod.Post, url, cuerpo, ct, token);

    public Task<RespuestaApi> PutAsync(string url, object cuerpo, CancellationToken ct, string? token = null) =>
        EnviarAsync(HttpMethod.Put, url, cuerpo, ct, token);

    public Task<RespuestaApi> DeleteAsync(string url, CancellationToken ct, string? token = null) =>
        EnviarAsync(HttpMethod.Delete, url, null, ct, token);

    /// <summary>GET de algo que no es un ApiResponse (p. ej. el swagger.json): devuelve el texto tal cual.</summary>
    public async Task<(HttpStatusCode Status, string Texto)> GetTextoAsync(string url, CancellationToken ct)
    {
        using var respuesta = await _cliente.GetAsync(url, ct);
        return (respuesta.StatusCode, await respuesta.Content.ReadAsStringAsync(ct));
    }

    /// <summary>SQL directo a la base de tests: para preparar datos que la API no expone o verificar lo que quedó guardado.</summary>
    public async Task EjecutarSqlAsync(string sql, CancellationToken ct)
    {
        await using var conexion = await AbrirAsync(ct);
        await using var comando = new SqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync(ct);
    }

    public async Task<T> EscalarAsync<T>(string sql, CancellationToken ct)
    {
        await using var conexion = await AbrirAsync(ct);
        await using var comando = new SqlCommand(sql, conexion);
        var valor = await comando.ExecuteScalarAsync(ct);
        return valor is null or DBNull
            ? throw new InvalidOperationException($"La consulta no devolvió ningún valor: {sql}")
            : (T)valor;
    }

    private async Task<RespuestaApi> EnviarAsync(HttpMethod metodo, string url, object? cuerpo, CancellationToken ct, string? token = null)
    {
        using var pedido = new HttpRequestMessage(metodo, url);
        if (cuerpo is not null)
            pedido.Content = JsonContent.Create(cuerpo);
        if (token is null && TokenPorDefecto is not null)
            token = await TokenPorDefecto();
        if (!string.IsNullOrEmpty(token))
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await _cliente.SendAsync(pedido, ct);
        var texto = await respuesta.Content.ReadAsStringAsync(ct);
        var json = texto.Length > 0 ? JsonDocument.Parse(texto).RootElement.Clone() : default;
        EscribirEnLaSalida(metodo, url, cuerpo, respuesta, json);
        return new RespuestaApi(respuesta.StatusCode, json, respuesta.Headers.Location);
    }

    // Sin escapar acentos ni eñes, para que la salida se lea como la escribió la API.
    private static readonly JsonSerializerOptions JsonLegible = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Deja el pedido y la respuesta en la salida del test: el Explorador de pruebas la muestra en el panel de detalles.
    private static void EscribirEnLaSalida(HttpMethod metodo, string url, object? cuerpo, HttpResponseMessage respuesta, JsonElement json)
    {
        var salida = TestContext.Current.TestOutputHelper;
        if (salida is null)
            return;

        salida.WriteLine($">>> {metodo} {url}");
        if (cuerpo is not null)
            salida.WriteLine(JsonSerializer.Serialize(cuerpo, JsonLegible));

        var ubicacion = respuesta.Headers.Location is { } location ? $"  Location: {location}" : string.Empty;
        salida.WriteLine($"<<< {(int)respuesta.StatusCode} {respuesta.StatusCode}{ubicacion}");
        if (json.ValueKind != JsonValueKind.Undefined)
            salida.WriteLine(JsonSerializer.Serialize(json, JsonLegible));
        salida.WriteLine(string.Empty);
    }

    private async Task<SqlConnection> AbrirAsync(CancellationToken ct)
    {
        var conexion = new SqlConnection(Cadena);
        await conexion.OpenAsync(ct);
        return conexion;
    }

    // Red de seguridad: si la API apuntara a otra base, los tests escribirían ahí. Se corta antes del primer test.
    private void VerificarQueLaApiUsaLaBaseDeTests()
    {
        using var scope = _factory.Services.CreateScope();
        var baseDeLaApi = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetDbConnection().Database;
        var baseDeTests = new SqlConnectionStringBuilder(Cadena).InitialCatalog;
        if (!string.Equals(baseDeLaApi, baseDeTests, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"La API apunta a '{baseDeLaApi}' y no a la base de tests '{baseDeTests}'.");
    }
}
