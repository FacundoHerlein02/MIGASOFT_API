namespace ApiWeb.Contracts.Seguridad;

/// <summary>Clave temporal de un reseteo. Sale una sola vez: la API no la guarda en claro y no la puede volver a dar.</summary>
public sealed record ClaveTemporalDTO
{
    public required int UsuarioId { get; init; }

    /// <summary>Se la pasa el administrador al usuario; al entrar la tiene que cambiar.</summary>
    public required string ClaveTemporal { get; init; }
}
