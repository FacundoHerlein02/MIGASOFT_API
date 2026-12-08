using System.Reflection;
using BizSeguridad.Domain;
using Microsoft.Data.SqlClient;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>Reglas de seguridad que garantiza el esquema: auditoría con FK a Usuario, el usuario SISTEMA y las semillas.</summary>
public class EsquemaSeguridadTests(ApiFixture api) : PruebaIntegracion(api)
{
    [Fact]
    public async Task La_auditoria_con_un_usuario_inexistente_se_rechaza()
    {
        var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync(
            $"INSERT Moneda(Codigo, Descripcion, Activo, CreateUserId) VALUES ('EUR', 'Euro', 1, {Inexistente})", Ct));

        error.Message.ShouldContain("FK_Moneda_CreateUser");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Moneda WHERE Codigo = 'EUR'", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task El_usuario_1_es_SISTEMA_y_no_puede_tener_clave()
    {
        (await Api.EscalarAsync<string>(
            "SELECT NombreUsuario FROM Usuario WHERE Id = 1 AND EsSistema = 1 AND ClaveHash IS NULL", Ct)).ShouldBe("SISTEMA");

        var error = await Should.ThrowAsync<SqlException>(() =>
            Api.EjecutarSqlAsync("UPDATE Usuario SET ClaveHash = 'hash' WHERE Id = 1", Ct));

        error.Message.ShouldContain("CK_Usuario_SistemaSinClave");
    }

    [Fact]
    public async Task El_nombre_de_un_usuario_dado_de_baja_no_se_reutiliza() =>
        await ConFilasTemporalesAsync(
            $"""
            INSERT Usuario(NombreUsuario, Nombre, Apellido, CreateUserId, IsDeleted, DeletedUserId, DeletedDateUtc)
            VALUES ('EXEMPLEADO', 'Ex', 'Empleado', {Usuario}, 1, {Usuario}, SYSUTCDATETIME());
            """,
            "DELETE Usuario WHERE NombreUsuario = 'EXEMPLEADO';",
            async () =>
            {
                var error = await Should.ThrowAsync<SqlException>(() => Api.EjecutarSqlAsync(
                    $"INSERT Usuario(NombreUsuario, Nombre, Apellido, CreateUserId) VALUES ('EXEMPLEADO', 'Otro', 'Empleado', {Usuario})", Ct));

                error.Message.ShouldContain("UX_Usuario_NombreUsuario");
            });

    [Fact]
    public async Task Todo_permiso_que_pide_el_codigo_esta_en_la_semilla()
    {
        var codigos = typeof(CodigosPermiso).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetRawConstantValue()!)
            // Los de los catálogos de negocio quedan sembrados aunque todavía no haya ABM que los pida.
            .Concat(["CATALOGOS_ALTA", "CATALOGOS_MODIFICAR", "CATALOGOS_BAJA"]);

        foreach (var codigo in codigos)
            (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Permiso WHERE Codigo = '{codigo}' AND IsDeleted = 0 AND Activo = 1", Ct))
                .ShouldBe(1, codigo);
    }

    [Fact]
    public async Task Administradores_tiene_todos_los_permisos_sembrados()
    {
        var permisos = await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Permiso WHERE IsDeleted = 0", Ct);
        var otorgados = await Api.EscalarAsync<int>("""
            SELECT COUNT(*) FROM GrupoPermiso gp
            JOIN Grupo g ON g.Id = gp.GrupoId
            WHERE g.Codigo = 'ADMINISTRADORES' AND gp.IsDeleted = 0
            """, Ct);

        permisos.ShouldBeGreaterThan(0);
        otorgados.ShouldBe(permisos);
    }

    [Fact]
    public async Task El_menu_sembrado_tiene_carpetas_sin_permiso_y_opciones_hijas_con_permiso()
    {
        var carpetasConPermiso = await Api.EscalarAsync<int>(
            "SELECT COUNT(*) FROM Opcion WHERE PadreId IS NULL AND PermisoId IS NOT NULL", Ct);
        var hijasSinPermiso = await Api.EscalarAsync<int>(
            "SELECT COUNT(*) FROM Opcion WHERE PadreId IS NOT NULL AND PermisoId IS NULL", Ct);
        var carpetasVacias = await Api.EscalarAsync<int>(
            "SELECT COUNT(*) FROM Opcion c WHERE c.PadreId IS NULL AND NOT EXISTS (SELECT 1 FROM Opcion h WHERE h.PadreId = c.Id)", Ct);

        carpetasConPermiso.ShouldBe(0);
        hijasSinPermiso.ShouldBe(0);
        carpetasVacias.ShouldBe(0);
        (await Api.EscalarAsync<int>("SELECT PermisoId FROM Opcion WHERE Codigo = 'CONFIGURACION.USUARIOS'", Ct))
            .ShouldBe(await Api.EscalarAsync<int>("SELECT Id FROM Permiso WHERE Codigo = 'USUARIOS_ADMINISTRAR'", Ct));
    }
}
