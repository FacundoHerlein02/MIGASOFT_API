namespace ApiWeb.Contracts.Seguridad;

/// <summary>Un permiso del catálogo visto desde un usuario: si lo termina teniendo y de dónde le viene.</summary>
public sealed record PermisoEfectivoDTO
{
    public required int PermisoId { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string Modulo { get; init; }
    public required bool Efectivo { get; init; }

    /// <summary>GRUPO, PERMITIDO (excepción que lo da), DENEGADO (excepción que lo quita) o null si no lo tiene.</summary>
    public required string? Origen { get; init; }

    /// <summary>Nombres de sus grupos activos que lo otorgan, aunque una excepción lo deniegue.</summary>
    public required IReadOnlyList<string> Grupos { get; init; }
}
