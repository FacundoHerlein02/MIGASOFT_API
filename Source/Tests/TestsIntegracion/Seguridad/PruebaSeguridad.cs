using System.Net;
using System.Text.Json;
using ApiWeb.Autenticacion;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Base de los tests de usuarios y grupos. Usuario, Grupo y GrupoPermiso tienen semilla y Respawn no los vacía:
/// antes de cada test se borra lo que agregaron los tests (usuarios después del 3 y grupos que no son ADMINISTRADORES).
/// Las tablas hijas (UsuarioGrupo, UsuarioPermiso, sesiones y bitácora) sí las vacía Respawn.
/// </summary>
public abstract class PruebaSeguridad(ApiFixture api) : PruebaIntegracion(api)
{
    protected const string RutaUsuarios = "MIGASOFT/usuarios";
    protected const string RutaGrupos = "MIGASOFT/grupos";
    protected const string Administradores = "ADMINISTRADORES";
    protected const string UsuariosAdministrar = "USUARIOS_ADMINISTRAR";
    protected const string RutaSesiones = "MIGASOFT/sesiones";
    protected const string RutaSesionActual = "MIGASOFT/sesiones/actual";
    protected const string Clave = "pan casero de campo";
    protected const string ClienteApp = "MIGASOFT.App 1.0";

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync("""
            UPDATE Usuario SET UpdatedUserId = NULL, DeletedUserId = NULL WHERE UpdatedUserId > 3 OR DeletedUserId > 3;
            DELETE GrupoPermiso WHERE GrupoId IN (SELECT Id FROM Grupo WHERE Codigo <> 'ADMINISTRADORES');
            DELETE Grupo WHERE Codigo <> 'ADMINISTRADORES';
            DELETE Usuario WHERE Id > 3;
            """, Ct);
        Api.TokenPorDefecto = TokenAdministradorAsync;
    }

    /// <summary>Nombre del administrador que opera en los tests de seguridad (ver <see cref="TokenAdministradorAsync"/>).</summary>
    protected const string AdministradorTests = "ADMIN.TESTS";

    private string? _tokenAdministrador;

    /// <summary>
    /// Los endpoints de seguridad piden USUARIOS_ADMINISTRAR: los pedidos sin token explícito los hace un administrador
    /// (ADMIN.TESTS, en ADMINISTRADORES). Se crea en el primer pedido que lo necesita, así un test que arranca sin
    /// administradores (la consola, la guardia) lo sigue viendo así hasta que usa la API.
    /// </summary>
    protected async Task<string> TokenAdministradorAsync()
    {
        if (_tokenAdministrador is not null)
            return _tokenAdministrador;

        var id = await Api.EscalarAsync<int>($"""
            INSERT Usuario(NombreUsuario, Nombre, Apellido, DebeCambiarClave, CreateUserId)
            VALUES ('{AdministradorTests}', 'Admin', 'De los tests', 0, {Usuario});
            DECLARE @id int = SCOPE_IDENTITY();
            INSERT UsuarioGrupo(UsuarioId, GrupoId, CreateUserId)
            SELECT @id, Id, {Usuario} FROM Grupo WHERE Codigo = '{Administradores}' AND IsDeleted = 0;
            SELECT @id;
            """, Ct);
        return _tokenAdministrador = await Api.EmitirTokenAsync(id, Ct);
    }

    /// <summary>Id del administrador de los tests: lo crea si todavía no existe.</summary>
    protected async Task<int> AdministradorTestsIdAsync()
    {
        await TokenAdministradorAsync();
        return await Api.EscalarAsync<int>($"SELECT Id FROM Usuario WHERE NombreUsuario = '{AdministradorTests}'", Ct);
    }

    /// <summary>
    /// Token de un usuario creado en el test, como si ya hubiera cambiado su clave temporal (el alta la deja pendiente).
    /// Toca la fila del usuario: un PUT posterior va con la versión que se lea después.
    /// </summary>
    protected async Task<string> TokenDeAsync(int usuarioId)
    {
        await Api.EjecutarSqlAsync($"UPDATE Usuario SET DebeCambiarClave = 0 WHERE Id = {usuarioId}", Ct);
        return await Api.EmitirTokenAsync(usuarioId, Ct);
    }

    protected Task<int> PermisoIdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM Permiso WHERE Codigo = '{codigo}'", Ct);

    protected Task<int> GrupoIdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM Grupo WHERE Codigo = '{codigo}' AND IsDeleted = 0", Ct);

    protected Task<RespuestaApi> AltaUsuarioAsync(
        string nombreUsuario, int[]? grupoIds = null, object[]? excepciones = null, string apellido = "Pérez", string? email = null) =>
        Api.PostAsync(RutaUsuarios, new
        {
            nombreUsuario,
            nombre = "Ana",
            apellido,
            email,
            grupoIds = grupoIds ?? [],
            excepciones = excepciones ?? []
        }, Ct);

    protected async Task<JsonElement> CrearUsuarioAsync(string nombreUsuario, int[]? grupoIds = null, object[]? excepciones = null) =>
        (await AltaUsuarioAsync(nombreUsuario, grupoIds, excepciones)).Debe(HttpStatusCode.Created).Data;

    /// <summary>Un usuario en el grupo ADMINISTRADORES.</summary>
    protected async Task<JsonElement> CrearAdministradorAsync(string nombreUsuario) =>
        await CrearUsuarioAsync(nombreUsuario, [await GrupoIdAsync(Administradores)]);

    protected async Task<JsonElement> UsuarioAsync(int id, string? token = null) =>
        (await Api.GetAsync($"{RutaUsuarios}/{id}", Ct, token)).Debe(HttpStatusCode.OK).Data;

    /// <summary>PUT con el estado actual del usuario, cambiando solo lo que se pasa.</summary>
    protected Task<RespuestaApi> ModificarUsuarioAsync(
        JsonElement actual, bool? activo = null, int[]? grupoIds = null, object[]? excepciones = null,
        string? rowVersion = null, string? nombreUsuario = null, string? token = null) =>
        Api.PutAsync($"{RutaUsuarios}/{actual.GetProperty("id").GetInt32()}", new
        {
            rowVersion = rowVersion ?? actual.GetProperty("rowVersion").GetString(),
            nombreUsuario = nombreUsuario ?? actual.GetProperty("nombreUsuario").GetString(),
            nombre = actual.GetProperty("nombre").GetString(),
            apellido = actual.GetProperty("apellido").GetString(),
            email = actual.GetProperty("email").GetString(),
            activo = activo ?? actual.GetProperty("activo").GetBoolean(),
            grupoIds = grupoIds ?? [.. actual.GetProperty("grupos").EnumerateArray().Select(g => g.GetProperty("id").GetInt32())],
            excepciones = excepciones ?? [.. actual.GetProperty("excepciones").EnumerateArray().Select(e => (object)new
            {
                permisoId = e.GetProperty("permisoId").GetInt32(),
                permitido = e.GetProperty("permitido").GetBoolean()
            })]
        }, Ct, token);

    protected Task<RespuestaApi> BajaUsuarioAsync(JsonElement actual) =>
        Api.DeleteAsync($"{RutaUsuarios}/{actual.GetProperty("id").GetInt32()}"
            + $"?rowVersion={Uri.EscapeDataString(actual.GetProperty("rowVersion").GetString()!)}", Ct);

    protected async Task<int> CrearGrupoAsync(string codigo, params string[] permisos)
    {
        var permisoIds = new List<int>();
        foreach (var permiso in permisos)
            permisoIds.Add(await PermisoIdAsync(permiso));

        return (await Api.PostAsync(RutaGrupos, new { codigo, nombre = $"Grupo {codigo}", permisoIds }, Ct))
            .Debe(HttpStatusCode.Created).Id;
    }

    protected async Task<JsonElement> GrupoAsync(int id) =>
        (await Api.GetAsync($"{RutaGrupos}/{id}", Ct)).Debe(HttpStatusCode.OK).Data;

    /// <summary>Una sesión abierta (refresh token vigente), como las que va a crear el login.</summary>
    protected Task AbrirSesionAsync(int usuarioId) => Api.EjecutarSqlAsync($"""
        INSERT UsuarioSesion(UsuarioId, RefreshTokenHash, FamiliaId, ExpiraDateUtc)
        VALUES ({usuarioId}, CRYPT_GEN_RANDOM(32), NEWID(), DATEADD(DAY, 7, SYSUTCDATETIME()));
        """, Ct);

    protected Task<string> SecurityStampAsync(int usuarioId) =>
        Api.EscalarAsync<string>($"SELECT CAST(SecurityStamp AS varchar(36)) FROM Usuario WHERE Id = {usuarioId}", Ct);

    /// <summary>Tokens que devuelven el login y la renovación.</summary>
    protected sealed record Tokens(string Acceso, string Refresh);

    /// <summary>Un usuario con clave definitiva, cargada por SQL (el alta no pone clave).</summary>
    protected async Task<JsonElement> CrearConClaveAsync(string nombreUsuario, int[]? grupoIds = null, object[]? excepciones = null)
    {
        var usuario = await CrearUsuarioAsync(nombreUsuario, grupoIds, excepciones);
        await GuardarHashAsync(usuario.GetProperty("id").GetInt32(), new HasherClaves().Hashear(Clave));
        return usuario;
    }

    protected Task GuardarHashAsync(int usuarioId, string hash) =>
        Api.EjecutarSqlAsync($"UPDATE Usuario SET ClaveHash = '{hash}', DebeCambiarClave = 0 WHERE Id = {usuarioId}", Ct);

    protected Task<RespuestaApi> IngresarAsync(string nombreUsuario, string clave = Clave) =>
        Api.PostAsync(RutaSesiones, new { nombreUsuario, clave, cliente = ClienteApp }, Ct, ApiFixture.SinToken);

    protected async Task<string> TokenAsync(string nombreUsuario, string clave = Clave) =>
        (await IngresarAsync(nombreUsuario, clave)).Debe(HttpStatusCode.Created).Data.GetProperty("accessToken").GetString()!;

    protected static Tokens TokensDe(RespuestaApi respuesta) => new(
        respuesta.Data.GetProperty("accessToken").GetString()!, respuesta.Data.GetProperty("refreshToken").GetString()!);

    protected async Task<Tokens> IniciarAsync(string nombreUsuario) =>
        TokensDe((await IngresarAsync(nombreUsuario)).Debe(HttpStatusCode.Created));

    protected Task<int> EventosAsync(int usuarioId, string tipo) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE UsuarioId = {usuarioId} AND Tipo = '{tipo}'", Ct);
}
