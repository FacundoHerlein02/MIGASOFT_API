using BizSeguridad.Domain;

namespace BizSeguridad.Commands;

/// <summary>
/// Estado final de un usuario: datos, si está activo, sus grupos y sus excepciones. Lo que no viene se quita.
/// Un administrador puede renombrar el login: el nombre viejo queda libre. RowVersion es la versión que vio la UI.
/// </summary>
public sealed record ModificacionUsuarioCommand(
    int UserId,
    int Id,
    byte[] RowVersion,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? Email,
    bool Activo,
    IReadOnlyList<int> GrupoIds,
    IReadOnlyList<ExcepcionPermiso> Excepciones);
