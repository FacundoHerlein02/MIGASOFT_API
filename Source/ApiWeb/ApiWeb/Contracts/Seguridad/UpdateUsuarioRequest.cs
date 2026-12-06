namespace ApiWeb.Contracts.Seguridad;

/// <summary>
/// Estado final de un usuario: lo que no viene en grupoIds o en excepciones se le quita.
/// </summary>
public sealed record UpdateUsuarioRequest : IDatosUsuarioRequest
{
    /// <summary>Usuario que modifica. Hasta que entre el login lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>Login. Si cambia, queda en la bitácora y el nombre viejo queda libre.</summary>
    public string NombreUsuario { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string Apellido { get; init; } = string.Empty;

    public string? Email { get; init; }

    /// <summary>false = no puede ingresar y se le cierran las sesiones. true por defecto, para no desactivarlo por accidente.</summary>
    public bool Activo { get; init; } = true;

    public IReadOnlyList<int> GrupoIds { get; init; } = [];

    public IReadOnlyList<ExcepcionPermisoRequest> Excepciones { get; init; } = [];
}
