using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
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
    // casos con otro usuario. Usuario tiene semilla, así que la limpieza no los borra y alcanza con crearlos una vez.
    private Task CrearUsuariosDePruebaAsync(CancellationToken ct) => EjecutarSqlAsync("""
        SET IDENTITY_INSERT Usuario ON;
        INSERT INTO Usuario (Id, NombreUsuario, Nombre, Apellido, CreateUserId)
        SELECT v.Id, v.NombreUsuario, 'Usuario', v.Apellido, 1
        FROM (VALUES (2, 'PRUEBA2', 'de prueba 2'), (3, 'PRUEBA3', 'de prueba 3')) AS v (Id, NombreUsuario, Apellido)
        WHERE NOT EXISTS (SELECT 1 FROM Usuario u WHERE u.Id = v.Id);
        SET IDENTITY_INSERT Usuario OFF;
        """, ct);

    /// <summary>Borra los datos de todas las tablas, menos los catálogos que cargan los scripts.</summary>
    public async Task LimpiarAsync(CancellationToken ct)
    {
        await using var conexion = await AbrirAsync(ct);
        await _limpiador.ResetAsync(conexion);
    }

    public Task<RespuestaApi> GetAsync(string url, CancellationToken ct) => EnviarAsync(HttpMethod.Get, url, null, ct);

    public Task<RespuestaApi> PostAsync(string url, object cuerpo, CancellationToken ct) => EnviarAsync(HttpMethod.Post, url, cuerpo, ct);

    public Task<RespuestaApi> PutAsync(string url, object cuerpo, CancellationToken ct) => EnviarAsync(HttpMethod.Put, url, cuerpo, ct);

    public Task<RespuestaApi> DeleteAsync(string url, CancellationToken ct) => EnviarAsync(HttpMethod.Delete, url, null, ct);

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

    private async Task<RespuestaApi> EnviarAsync(HttpMethod metodo, string url, object? cuerpo, CancellationToken ct)
    {
        using var pedido = new HttpRequestMessage(metodo, url);
        if (cuerpo is not null)
            pedido.Content = JsonContent.Create(cuerpo);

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
