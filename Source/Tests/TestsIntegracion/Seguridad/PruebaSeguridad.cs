using System.Net;
using System.Text.Json;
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

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync("""
            UPDATE Usuario SET UpdatedUserId = NULL, DeletedUserId = NULL WHERE UpdatedUserId > 3 OR DeletedUserId > 3;
            DELETE GrupoPermiso WHERE GrupoId IN (SELECT Id FROM Grupo WHERE Codigo <> 'ADMINISTRADORES');
            DELETE Grupo WHERE Codigo <> 'ADMINISTRADORES';
            DELETE Usuario WHERE Id > 3;
            """, Ct);
    }

    protected Task<int> PermisoIdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM Permiso WHERE Codigo = '{codigo}'", Ct);

    protected Task<int> GrupoIdAsync(string codigo) =>
        Api.EscalarAsync<int>($"SELECT Id FROM Grupo WHERE Codigo = '{codigo}' AND IsDeleted = 0", Ct);

    protected Task<RespuestaApi> AltaUsuarioAsync(
        string nombreUsuario, int[]? grupoIds = null, object[]? excepciones = null, string apellido = "Pérez", string? email = null) =>
        Api.PostAsync(RutaUsuarios, new
        {
            userId = Usuario,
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

    protected async Task<JsonElement> UsuarioAsync(int id) =>
        (await Api.GetAsync($"{RutaUsuarios}/{id}", Ct)).Debe(HttpStatusCode.OK).Data;

    /// <summary>PUT con el estado actual del usuario, cambiando solo lo que se pasa.</summary>
    protected Task<RespuestaApi> ModificarUsuarioAsync(
        JsonElement actual, int actor = Usuario, bool? activo = null, int[]? grupoIds = null, object[]? excepciones = null,
        string? rowVersion = null, string? nombreUsuario = null) =>
        Api.PutAsync($"{RutaUsuarios}/{actual.GetProperty("id").GetInt32()}", new
        {
            userId = actor,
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
        }, Ct);

    protected Task<RespuestaApi> BajaUsuarioAsync(JsonElement actual, int actor = Usuario) =>
        Api.DeleteAsync($"{RutaUsuarios}/{actual.GetProperty("id").GetInt32()}?userId={actor}"
            + $"&rowVersion={Uri.EscapeDataString(actual.GetProperty("rowVersion").GetString()!)}", Ct);

    protected async Task<int> CrearGrupoAsync(string codigo, params string[] permisos)
    {
        var permisoIds = new List<int>();
        foreach (var permiso in permisos)
            permisoIds.Add(await PermisoIdAsync(permiso));

        return (await Api.PostAsync(RutaGrupos, new { userId = Usuario, codigo, nombre = $"Grupo {codigo}", permisoIds }, Ct))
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

    protected Task<int> EventosAsync(int usuarioId, string tipo) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE UsuarioId = {usuarioId} AND Tipo = '{tipo}'", Ct);
}
