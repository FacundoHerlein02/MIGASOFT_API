using System.Net;
using System.Text.RegularExpressions;
using ApiWeb.Autenticacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Autorización de punta a punta sobre todos los endpoints de la API (los que tiene registrados, no una lista a mano):
/// sin token no entra nadie, sin el permiso de la acción tampoco, y con ese permiso solo ya alcanza. Qué permiso pide
/// cada acción lo fija TestsArquitectura/AutorizacionEndpointsTests.
/// </summary>
public partial class AutorizacionTests(ApiFixture api) : PruebaSeguridad(api)
{
    private sealed record Endpoint(string Metodo, string Url, string? Permiso, bool Anonimo, bool PermitidoConClaveTemporal)
    {
        public override string ToString() => $"{Metodo} {Url}";
    }

    // Los ids de la ruta apuntan a algo que no existe: si el pedido pasa la autorización, no cambia nada.
    private IReadOnlyList<Endpoint> Endpoints() => [.. Api.Servicios.GetRequiredService<EndpointDataSource>().Endpoints
        .OfType<RouteEndpoint>()
        // Uno sin método (p. ej. MapHealthChecks sin restringir) respondería a todos: queda como "*" y PedirAsync lo rechaza.
        .Select(e => new Endpoint(
            e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Single() ?? "*",
            ParametroDeRuta().Replace(e.RoutePattern.RawText!, Inexistente.ToString()),
            e.Metadata.GetMetadata<RequierePermisoAttribute>()?.Permiso,
            e.Metadata.GetMetadata<IAllowAnonymous>() is not null,
            e.Metadata.GetMetadata<PermitidoConClaveTemporalAttribute>() is not null))
        // El logout va último: cierra la sesión del token que usan los pedidos siguientes.
        .OrderBy(e => e.ToString() == "DELETE MIGASOFT/sesiones/actual")];

    private Task<RespuestaApi> PedirAsync(Endpoint endpoint, string token) => endpoint.Metodo switch
    {
        "GET" => Api.GetAsync(endpoint.Url, Ct, token),
        "POST" => Api.PostAsync(endpoint.Url, null, Ct, token),
        "PUT" => Api.PutAsync(endpoint.Url, new { }, Ct, token),
        "DELETE" => Api.DeleteAsync(endpoint.Url, Ct, token),
        _ => throw new InvalidOperationException($"Método no previsto: {endpoint}")
    };

    [Fact]
    public async Task Sin_token_ningun_endpoint_responde_salvo_el_login_la_renovacion_y_el_health_check()
    {
        var endpoints = Endpoints();
        endpoints.Where(e => e.Anonimo).Select(e => e.ToString()).Order()
            .ShouldBe(["GET /health", "POST MIGASOFT/sesiones", "POST MIGASOFT/sesiones/renovaciones"]);

        foreach (var endpoint in endpoints.Where(e => !e.Anonimo))
            (await PedirAsync(endpoint, ApiFixture.SinToken)).Status.ShouldBe(HttpStatusCode.Unauthorized, endpoint.ToString());
    }

    [Fact]
    public async Task Un_endpoint_sin_atributos_exige_token()
    {
        // Hoy todas las acciones declaran su atributo: la política por defecto es la red para la que se olvide.
        var politica = await Api.Servicios.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();

        politica.ShouldNotBeNull().Requirements.ShouldContain(r => r is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public async Task Sin_el_permiso_de_la_accion_responde_403_y_los_catalogos_alcanzan_con_el_token()
    {
        var token = await TokenSinPermisosAsync();

        foreach (var endpoint in Endpoints().Where(e => !e.Anonimo))
        {
            var respuesta = await PedirAsync(endpoint, token);
            if (endpoint.Permiso is not null)
                respuesta.Debe(HttpStatusCode.Forbidden, "SEG_SIN_PERMISO");
            else
                respuesta.Status.ShouldNotBeOneOf([HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden], endpoint.ToString());
        }
    }

    [Fact]
    public async Task Con_solo_el_permiso_de_la_accion_pasa_la_autorizacion()
    {
        var token = await TokenSinPermisosAsync();
        var usuarioId = await Api.EscalarAsync<int>("SELECT Id FROM Usuario WHERE NombreUsuario = 'sin.permisos'", Ct);

        foreach (var endpoint in Endpoints().Where(e => e.Permiso is not null))
        {
            // Los permisos se leen de la base en cada pedido: cambiarlos acá vale para el pedido siguiente.
            await Api.EjecutarSqlAsync($"""
                DELETE UsuarioPermiso WHERE UsuarioId = {usuarioId};
                INSERT UsuarioPermiso(UsuarioId, PermisoId, Permitido, CreateUserId)
                SELECT {usuarioId}, Id, 1, {Usuario} FROM Permiso WHERE Codigo = '{endpoint.Permiso}';
                """, Ct);

            (await PedirAsync(endpoint, token)).Status
                .ShouldNotBeOneOf([HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden], endpoint.ToString());
        }
    }

    [Fact]
    public async Task Con_clave_temporal_solo_responden_la_sesion_y_el_cambio_de_clave()
    {
        var id = (await CrearUsuarioAsync("temporal")).GetProperty("id").GetInt32();
        // El alta deja la clave temporal pendiente: es el estado de quien recibió un reseteo.
        var token = await Api.EmitirTokenAsync(id, Ct);
        var endpoints = Endpoints();
        // Fijado acá: marcar otra acción con [PermitidoConClaveTemporal] la abre a quien todavía no cambió la clave.
        endpoints.Where(e => e.PermitidoConClaveTemporal).Select(e => e.ToString()).Order()
            .ShouldBe(["DELETE MIGASOFT/sesiones/actual", "GET MIGASOFT/sesiones/actual", "PUT MIGASOFT/usuarios/actual/clave"]);

        foreach (var endpoint in endpoints.Where(e => !e.Anonimo && !e.PermitidoConClaveTemporal))
            (await PedirAsync(endpoint, token)).Debe(HttpStatusCode.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE");
    }

    private async Task<string> TokenSinPermisosAsync() =>
        await TokenDeAsync((await CrearUsuarioAsync("sin.permisos")).GetProperty("id").GetInt32());

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex ParametroDeRuta();
}
