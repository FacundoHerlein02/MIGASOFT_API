using ApiWeb.Contracts.Seguridad;
using BizSeguridad.QueryResults;

namespace ApiWeb.Presenters.Seguridad;

/// <summary>Traduce la sesión y las claves al contrato JSON. El SecurityStamp y los hashes nunca salen de la API.</summary>
public static class SesionPresenter
{
    public static SesionDTO Present(SesionIniciada iniciada) => new()
    {
        AccessToken = iniciada.AccessToken,
        AccessTokenExpiraUtc = iniciada.AccessTokenExpiraUtc,
        RefreshToken = iniciada.RefreshToken,
        SesionExpiraUtc = iniciada.Sesion.ExpiraUtc,
        Usuario = PresentUsuario(iniciada.Sesion)
    };

    public static SesionActualDTO PresentActual(SesionVigente sesion) => new()
    {
        SesionExpiraUtc = sesion.ExpiraUtc,
        Usuario = PresentUsuario(sesion)
    };

    public static ClaveCambiadaDTO PresentClaveCambiada(ClaveCambiada cambiada) => new()
    {
        AccessToken = cambiada.AccessToken,
        AccessTokenExpiraUtc = cambiada.AccessTokenExpiraUtc,
        SesionExpiraUtc = cambiada.Sesion.ExpiraUtc,
        Usuario = PresentUsuario(cambiada.Sesion)
    };

    public static ClaveTemporalDTO PresentClaveTemporal(ClaveTemporal temporal) => new()
    {
        UsuarioId = temporal.UsuarioId,
        ClaveTemporal = temporal.Clave
    };

    private static UsuarioSesionDTO PresentUsuario(SesionVigente sesion) => new()
    {
        Id = sesion.UsuarioId,
        NombreUsuario = sesion.NombreUsuario,
        Nombre = sesion.Nombre,
        Apellido = sesion.Apellido,
        DebeCambiarClave = sesion.DebeCambiarClave,
        Permisos = sesion.Permisos
    };
}
