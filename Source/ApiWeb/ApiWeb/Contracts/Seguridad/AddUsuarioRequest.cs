namespace ApiWeb.Contracts.Seguridad;

/// <summary>Alta de un usuario. Nace sin clave: no puede ingresar hasta que un administrador le asigne una temporal.</summary>
public sealed record AddUsuarioRequest : IDatosUsuarioRequest
{
    /// <summary>Usuario que da el alta. Hasta que entre el login lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>Login: de 3 a 30 letras, números, punto, guion o guion bajo. El de un usuario dado de baja no se reutiliza.</summary>
    public string NombreUsuario { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string Apellido { get; init; } = string.Empty;

    public string? Email { get; init; }

    /// <summary>Grupos a los que pertenece.</summary>
    public IReadOnlyList<int> GrupoIds { get; init; } = [];

    /// <summary>Excepciones individuales a los permisos de sus grupos.</summary>
    public IReadOnlyList<ExcepcionPermisoRequest> Excepciones { get; init; } = [];
}
