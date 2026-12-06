using BizSeguridad.Domain;

namespace BizSeguridad.Commands;

/// <summary>
/// Alta de un usuario con sus grupos y sus excepciones de permisos. Nace sin clave: no puede ingresar hasta que un
/// administrador le asigne una temporal.
/// </summary>
public sealed record AltaUsuarioCommand(
    int UserId,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? Email,
    IReadOnlyList<int> GrupoIds,
    IReadOnlyList<ExcepcionPermiso> Excepciones);
