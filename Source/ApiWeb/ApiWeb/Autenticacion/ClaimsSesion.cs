namespace ApiWeb.Autenticacion;

/// <summary>
/// Lo único que lleva el token: quién es, de qué sesión y con qué SecurityStamp. Los permisos no van en el token:
/// se leen de la base en cada request, así un cambio se aplica al instante.
/// </summary>
public static class ClaimsSesion
{
    public const string UsuarioId = "sub";
    public const string SesionId = "sid";
    public const string SecurityStamp = "stamp";
}
