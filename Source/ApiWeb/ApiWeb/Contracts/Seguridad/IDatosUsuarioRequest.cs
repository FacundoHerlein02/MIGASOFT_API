namespace ApiWeb.Contracts.Seguridad;

/// <summary>Lo común al alta y a la modificación de un usuario, para validarlo una sola vez.</summary>
public interface IDatosUsuarioRequest
{
    string NombreUsuario { get; }
    string Nombre { get; }
    string Apellido { get; }
    string? Email { get; }
    IReadOnlyList<int> GrupoIds { get; }
    IReadOnlyList<ExcepcionPermisoRequest> Excepciones { get; }
}
